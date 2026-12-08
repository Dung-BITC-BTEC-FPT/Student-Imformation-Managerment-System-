using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Application;

public sealed class ClassWorkspaceQuery(ICourseRecords courses, IProgramRecords programs, ITermRecords terms, IClassRecords classes,
    ISectionRecords sections, IScheduleRecords schedule, AccountAdministration accounts)
{
    public async Task<IReadOnlyList<ClassWorkspaceSummary>> LoadAsync(IReadOnlyList<StudentClass> groups, string? termCode = null)
    {
        if (groups.Count == 0)
            return [];

        var classIds = groups.Select(item => item.Id).ToHashSet();
        var students = classes.ClassSizes(classIds, termCode);
        var assignments = sections.SectionsForClasses(classIds).Where(item => termCode is null || item.TermCode == termCode).ToArray();
        var assignmentsByClass = assignments.ToLookup(item => item.ClassId);
        var lessons = assignments.Length == 0 ? [] : schedule.MeetingsForSections(assignments.Select(item => item.Id).ToHashSet());
        var lessonsBySubject = lessons.ToLookup(item => item.SectionId);
        var teachers = assignments.Length == 0 ? [] : await accounts.FacultyOptionsAsync(activeOnly: false);
        var teachersById = teachers.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var courseNames = courses.ExportCourses().ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase);
        var programNames = programs.Programs().ToDictionary(item => item.Code, item => item.Name, StringComparer.OrdinalIgnoreCase);
        var termsByCode = terms.Terms().ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);

        return groups.Select(group =>
        {
            var term = termsByCode.GetValueOrDefault(termCode ?? group.StartTermCode);
            var program = programNames.GetValueOrDefault(group.ProgramCode);
            var activeTerm = termCode ?? group.StartTermCode;
            var subjects = assignmentsByClass[group.Id].Where(section => section.TermCode == activeTerm).Select(section => new WorkspaceSubject(section,
                courseNames.GetValueOrDefault(section.CourseCode, section.CourseCode), teachersById.GetValueOrDefault(section.FacultyId),
                lessonsBySubject[section.Id].OrderBy(item => ((int)item.Day + 6) % 7).ThenBy(item => item.Start).ToArray()))
                .OrderBy(item => item.Course, StringComparer.OrdinalIgnoreCase).ToArray();
            var studentCount = students.GetValueOrDefault(group.Id);
            var scheduled = term is null ? 0 : subjects.Count(subject => subject.Lessons.Any(lesson =>
                Enum.IsDefined(lesson.Day) && lesson.Start < lesson.End && !string.IsNullOrWhiteSpace(lesson.Room)
                && ScheduleConflictValidator.HasWeekday(term.StartDate, term.LastTeachingDate, lesson.Day)));
            var progress = new SetupProgress(program is not null && term is not null, studentCount > 0,
                subjects.Any(item => item.Teacher is { IsActive: true }), subjects.Length > 0 && subjects.Length == scheduled,
                subjects.Any(item => item.Teacher is not { IsActive: true }));
            return new ClassWorkspaceSummary(group, program ?? group.ProgramCode, term?.Name ?? group.TermCode,
                studentCount, subjects, subjects.Where(item => item.Teacher is not null)
                    .Select(item => item.Section.FacultyId).Distinct(StringComparer.Ordinal).Count(), scheduled, progress);
        }).ToArray();
    }
}
