using System.Security.Cryptography;
using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed class CsvMigrationService(CsvAcademicStore store)
{
    internal void UpgradeAcademicLifecycle(IReadOnlyDictionary<string, string> facultyMap)
    {
        using var gate = store.Writes.Acquire();
        CsvClassJournal.Recover(store);
        var queries = new CsvAcademicQueries(store);
        var groups = store.Classes.Read().ToArray();
        var terms = store.Terms.Read().ToArray();
        var byTerm = terms.ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        var roster = queries.ReadMemberships();
        var knownProfiles = store.Faculty.Read().Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sections = queries.ReadSections().Select(item => facultyMap.TryGetValue(item.FacultyId, out var id) ? item with { FacultyId = id } : item).ToArray();
        if (groups.GroupBy(item => item.Code, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
            throw new AcademicRuleException("Repeated legacy class codes require an explicit cohort mapping before enabling the new schema.");
        if (sections.Any(item => !knownProfiles.Contains(item.FacultyId)))
            throw new AcademicRuleException("A teaching assignment has no mapped Faculty profile. Check the configured Identity database.");
        foreach (var group in roster.GroupBy(item => item.StudentId, StringComparer.OrdinalIgnoreCase))
        {
            if (group.Any(item => !byTerm.ContainsKey(item.StartTermCode)
                || item.EndTermCodeExclusive.Length > 0 && !byTerm.ContainsKey(item.EndTermCodeExclusive)))
                throw new AcademicRuleException("A class membership uses an unknown semester. Correct the referencing records before migration.");
            var priorEnd = DateOnly.MinValue;
            foreach (var item in group.OrderBy(item => byTerm[item.StartTermCode]))
            {
                var start = byTerm[item.StartTermCode];
                var end = item.EndTermCodeExclusive.Length == 0 ? DateOnly.MaxValue : byTerm[item.EndTermCodeExclusive];
                if (start < priorEnd || end <= start)
                    throw new AcademicRuleException("Ambiguous class membership ranges require review before migration.");
                priorEnd = end;
            }
        }

        var archive = Path.Combine(store.DataDirectory, "academic-lifecycle-backup");
        Directory.CreateDirectory(archive);
        foreach (var file in new[] { store.Students.Name, store.Classes.Name, store.ClassEnrollments.Name, store.Sections.Name, store.Terms.Name })
        {
            var target = Path.Combine(archive, file);
            if (!File.Exists(target)) File.Copy(Path.Combine(store.DataDirectory, file), target);
        }
        var mapTable = new CsvTable<(string Account, string Profile)>(Path.Combine(archive, "faculty-account-map.csv"),
            ["IdentityUserId", "FacultyId"], row => (row[0], row[1]), item => [item.Account, item.Profile]);
        mapTable.Replace(facultyMap.OrderBy(item => item.Key).Select(item => (item.Key, item.Value)));

        // Rewrites are repeatable. Existing dates are preserved until their season and break are confirmed.
        store.Students.Replace(store.Students.Read());
        store.Terms.Replace(terms);
        store.Classes.Replace(groups);
        store.ClassEnrollments.Replace(roster);
        store.Sections.Replace(sections);
    }

    internal static bool HasLegacySections(string directory)
    {
        var path = Path.Combine(directory, "sections.csv");
        return File.Exists(path) && File.ReadLines(path).FirstOrDefault()?.Replace("\"", "", StringComparison.Ordinal)
            == "Id,Code,TermCode,CourseCode,FacultyId";
    }

    internal static IEnumerable<Section> ReadLegacySections(string directory) =>
        new CsvTable<Section>(Path.Combine(directory, "sections.csv"), ["Id", "Code", "TermCode", "CourseCode", "FacultyId"],
            row => new(Guid.Parse(row[0]), row[1], row[2], row[3], row[4]), _ => throw new NotSupportedException()).Read();
        
    internal void UpgradeSectionSchema(string directory, bool allowLegacyMigration)
    {
        if (!HasLegacySections(directory))
        {
            if (allowLegacyMigration)
                RetireLegacyRosters(directory);
            return;
        }
        if (!allowLegacyMigration)
            throw new InvalidDataException("Run migrate-academic-data after backing up the legacy data.");

        var original = ReadLegacySections(directory).ToArray();
        var roster = File.Exists(Path.Combine(directory, "section-enrollments.csv")) ? store.LegacyEnrollments.Read().ToArray() : [];
        var assignments = File.Exists(Path.Combine(directory, "enrollments.csv")) ? store.LegacyAssignments.Read().ToArray() : [];
        var termCodes = store.Terms.Read().Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var coursesByCode = store.Courses.Read().ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        var studentsById = store.Students.Read().ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
        var programsByCode = store.Programs.Read().Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var byId = original.ToDictionary(item => item.Id);
        var newClasses = new List<StudentClass>();
        var newRoster = new List<ClassEnrollment>();
        var termStudents = new HashSet<(string Term, string Student)>();
        var issues = new List<string>();
        foreach (var section in original)
        {
            if (!termCodes.Contains(section.TermCode) || !coursesByCode.TryGetValue(section.CourseCode, out var course)
                || !programsByCode.Contains(course.ProgramCode) || string.IsNullOrWhiteSpace(section.FacultyId))
            {
                issues.Add($"Section {section.Id} has an invalid term, course, program or faculty reference.");
                continue;
            }
            // Each legacy section starts as its own class; guessing common cohorts could change academic history.
            newClasses.Add(new(section.Id, section.Code, section.Code, course.ProgramCode, section.TermCode));
        }
        var classById = newClasses.ToDictionary(item => item.Id);
        foreach (var member in roster)
        {
            if (!classById.TryGetValue(member.SectionId, out var group) || !studentsById.TryGetValue(member.StudentId, out var student)
                || !Same(group.ProgramCode, student.ProgramCode))
            {
                issues.Add($"Invalid roster reference for section {member.SectionId} and student {member.StudentId}.");
                continue;
            }
            if (!termStudents.Add((group.TermCode.ToUpperInvariant(), student.Id.ToUpperInvariant())))
                issues.Add($"Ambiguous roster for student {student.Id} in term {group.TermCode}; map the legacy sections explicitly.");
            newRoster.Add(new(group.Id, student.Id));
        }
        var rosterKeys = newRoster.Select(item => (item.ClassId, item.StudentId.ToUpperInvariant())).ToHashSet();
        if (store.Meetings.Read().Any(item => !byId.ContainsKey(item.SectionId)))
            issues.Add("A meeting refers to an unknown legacy section.");
        if (store.Results.Read().Any(item => !rosterKeys.Contains((item.SectionId, item.StudentId.ToUpperInvariant()))))
            issues.Add("A result has no matching legacy roster entry.");
        if (newClasses.GroupBy(item => (item.TermCode.ToUpperInvariant(), item.Code.ToUpperInvariant())).Any(group => group.Count() > 1))
            issues.Add("Legacy section codes repeat within the same term.");

        var archive = Path.Combine(directory, "legacy-section-schema");
        Directory.CreateDirectory(archive);
        File.WriteAllLines(Path.Combine(archive, "migration-errors.txt"), issues);
        if (issues.Count > 0)
            throw new InvalidDataException("Legacy CSV migration requires review. See legacy-section-schema/migration-errors.txt.");

        var represented = newRoster.Select(item => (item.StudentId.ToUpperInvariant(), byId[item.ClassId].CourseCode.ToUpperInvariant())).ToHashSet();
        File.WriteAllLines(Path.Combine(archive, "unmapped-course-assignments.txt"), assignments
            .Where(item => !represented.Contains((item.StudentId.ToUpperInvariant(), item.CourseCode.ToUpperInvariant())))
            .Select(item => $"{item.StudentId} | {item.CourseCode} | {item.AssignedAt:O}"));
        foreach (var file in new[] { "sections.csv", "section-enrollments.csv", "enrollments.csv" })
        {
            var source = Path.Combine(directory, file);
            var target = Path.Combine(archive, file);
            if (File.Exists(source) && !File.Exists(target))
                File.Copy(source, target);
        }

        // The old section header is the commit marker. A retry rewrites the staged tables until this replacement succeeds.
        store.Classes.Replace(newClasses);
        store.ClassEnrollments.Replace(newRoster);
        store.Sections.Replace(original.Select(item => item with { ClassId = item.Id }));
        RetireLegacyRosters(directory);
    }

    private static void RetireLegacyRosters(string directory)
    {
        foreach (var name in new[] { "enrollments.csv", "section-enrollments.csv" })
        {
            var source = Path.Combine(directory, name);
            var backup = Path.Combine(directory, "legacy-section-schema", name);
            if (!File.Exists(source) || !File.Exists(backup))
                continue;
            bool identical;
            using (var sourceStream = File.OpenRead(source))
            using (var backupStream = File.OpenRead(backup))
                identical = SHA256.HashData(sourceStream).SequenceEqual(SHA256.HashData(backupStream));
            if (identical) File.Delete(source);
        }
    }
}
