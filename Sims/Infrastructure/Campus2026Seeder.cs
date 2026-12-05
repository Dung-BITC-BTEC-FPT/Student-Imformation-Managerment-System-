using Sims.Academics;

namespace Sims.Infrastructure;

internal sealed class Campus2026Seeder(IAcademicRecords records, IFacultyRecords faculty, IClassRecords classes,
    ITermRecords terms, ISectionRecords sections, IScheduleRecords schedule, AcademicDataVerifier verifier)
{
    private sealed record ProgramCatalog(string Code, string Name, string[] Titles);
    private sealed record PlannedLesson(Section Section, DayOfWeek Day, int Slot, string Room);

    private static readonly ProgramCatalog[] Catalog =
    [
        new("IT", "Information Technology", ["Programming Fundamentals", "Computer Systems", "Database Design",
            "Web Development", "Object-Oriented Programming", "Computer Networks", "Software Engineering", "Cloud Fundamentals", "Application Development",
            "Data Structures", "Linux Administration", "Human-Computer Interaction", "API Development", "Mobile Development", "Systems Analysis",
            "Software Testing", "DevOps Practices", "IT Project Management"]),
        new("BUS", "Business Administration", ["Business Fundamentals", "Principles of Management", "Business Communication",
            "Marketing Principles", "Business Statistics", "Human Resource Management", "Operations Management", "Business Strategy", "Entrepreneurship",
            "Business Law", "Consumer Behaviour", "Organizational Behaviour", "Supply Chain Management", "Digital Marketing", "Managerial Finance",
            "Project Management", "International Business", "Business Analytics"]),
        new("DES", "Graphic Design", ["Design Fundamentals", "Typography", "Colour Theory",
            "Digital Illustration", "Layout Design", "Design Research", "Brand Identity", "Motion Graphics", "Portfolio Development",
            "Visual Communication", "Image Editing", "Drawing and Composition", "Editorial Design", "Photography", "Packaging Design",
            "Interaction Design", "Design Production", "Creative Direction"]),
        new("CYB", "Cybersecurity", ["Security Principles", "Networking Essentials", "Operating Systems",
            "Information Assurance", "Secure Coding", "Identity and Access Management", "Digital Forensics", "Incident Response", "Security Governance",
            "Cryptography Fundamentals", "Risk Management", "Data Protection", "Cloud Security", "Application Security", "Security Monitoring",
            "Security Architecture", "Business Continuity", "Security Audit"]),
        new("ACC", "Accounting and Finance", ["Financial Accounting", "Principles of Economics", "Business Mathematics",
            "Management Accounting", "Financial Reporting", "Corporate Finance", "Auditing", "Taxation Fundamentals", "Financial Analysis",
            "Cost Accounting", "Accounting Information Systems", "Commercial Law", "Budgeting", "Investment Fundamentals", "Internal Controls",
            "Financial Modelling", "Public Sector Accounting", "Ethics in Finance"])
    ];

    private static readonly string[] FacultyNames =
    [
        "Nguyễn Minh Anh", "Trần Quốc Bảo", "Lê Thu Hà", "Phạm Hoàng Nam", "Võ Ngọc Linh", "Đặng Minh Quân",
        "Bùi Thảo Trang", "Đỗ Đức Huy", "Hồ Phương Mai", "Ngô Tuấn Kiệt", "Dương Thanh Vy", "Vũ Hải Đăng"
    ];
    private static readonly string[] StudentFamilies = ["Nguyễn", "Trần", "Lê", "Phạm", "Võ", "Đặng", "Bùi", "Đỗ", "Hồ", "Ngô"];
    private static readonly string[] StudentNames = ["Minh Anh", "Gia Bảo", "Ngọc Chi", "Hải Đăng", "Thu Hà", "Minh Khang", "Phương Linh", "Hoàng Nam", "Thanh Trúc", "Tuấn Vũ"];
    private static readonly string[] Rooms = ["Room A", "Room B", "Room C", "Lab 01", "Lab 02"];
    private static readonly TimeOnly[] Starts = [new(7, 15), new(9, 25)];

    internal void Run(TextWriter output)
    {
        foreach (var existing in records.Programs()) records.DeleteProgram(existing.Code);
        foreach (var program in Catalog) records.SaveProgram(new(program.Code, program.Name), editing: false);

        var semesters = Enumerable.Range(0, 3).Select(index =>
        {
            var season = (SemesterSeason)(index + 1);
            var start = new DateOnly(2026, index * 4 + 1, 1);
            var end = start.AddMonths(4).AddDays(-1);
            var code = new[] { "SP26", "SU26", "FA26" }[index];
            return new Term(code, $"{season.ToString().ToUpperInvariant()} 2026", start, end, 2026, season, end.AddDays(-10));
        }).ToArray();
        foreach (var term in semesters) terms.AddTerm(term);

        var instructors = FacultyNames.Select((name, index) => new FacultyProfile($"F{index + 1:D2}", name,
            $"faculty{index + 1:D2}@campus2026.example.test", index % 2 == 0 ? ProfileGender.Female : ProfileGender.Male)).ToArray();
        foreach (var person in instructors) faculty.Save(person, editing: false);

        var groups = new List<StudentClass>();
        var planned = new List<PlannedLesson>();
        for (var programNumber = 0; programNumber < Catalog.Length; programNumber++)
        {
            var program = Catalog[programNumber];
            var courses = program.Titles.Select((title, index) => new Course($"{program.Code}{101 + index}", title, program.Code, true)).ToArray();
            foreach (var course in courses) records.AddCourse(course);
            for (var track = 0; track < 2; track++)
            {
                var group = new StudentClass(Guid.NewGuid(), $"{program.Code}26{(char)('A' + track)}", $"{program.Name} 2026 {(char)('A' + track)}",
                    program.Code, semesters[0].Code);
                var members = new List<string>();
                for (var position = 0; position < StudentNames.Length; position++)
                {
                    var family = programNumber * 2 + track;
                    var number = family * StudentNames.Length + position + 1;
                    var id = $"S26{number:D3}";
                    records.Register(new(id, $"{StudentFamilies[family]} {StudentNames[position]}", $"student{number:D3}@campus2026.example.test",
                        new DateOnly(2007, (number % 12) + 1, (number % 25) + 1), program.Code, "",
                        Gender: position % 2 == 0 ? ProfileGender.Female : ProfileGender.Male));
                    members.Add(id);
                }
                classes.SaveClass(group, editing: false, studentIds: members);
                groups.Add(group);
                for (var termNumber = 0; termNumber < semesters.Length; termNumber++)
                {
                    for (var subjectNumber = 0; subjectNumber < 3; subjectNumber++)
                    {
                        var course = courses[track * 9 + termNumber * 3 + subjectNumber];
                        var section = new Section(Guid.NewGuid(), $"{group.Code}-{course.Code}", semesters[termNumber].Code, course.Code, "", group.Id);
                        var day = (DayOfWeek)(1 + 2 * subjectNumber + programNumber % 2);
                        var slot = (track + subjectNumber + termNumber) % 2;
                        planned.Add(new(section, day, slot, Rooms[programNumber]));
                    }
                }
            }
        }
        var ordered = planned.OrderBy(item => item.Section.TermCode).ThenBy(item => item.Day).ThenBy(item => item.Slot)
            .ThenBy(item => item.Room).ToArray();
        for (var index = 0; index < ordered.Length; index++)
        {
            var lesson = ordered[index];
            var section = lesson.Section with { FacultyId = instructors[index % instructors.Length].Id };
            sections.AddSection(section);
            var start = Starts[lesson.Slot];
            schedule.SaveMeeting(new(Guid.NewGuid(), section.Id, lesson.Day, start, start.AddHours(2), lesson.Room));
        }

        VerifyCohorts(groups, semesters, instructors.Length);
        var integrity = verifier.Verify(null);
        if (integrity.Errors.Count > 0)
            throw new AcademicRuleException("Campus dataset failed validation. " + string.Join(" ", integrity.Errors.Take(5)));
        var counts = records.CountRecords();
        output.WriteLine($"Campus 2026 ready. {counts.Students} students, {faculty.Profiles().Count} faculty, {Catalog.Length} programs, {counts.Courses} courses, {groups.Count} classes, {semesters.Length} semesters, {ordered.Length} weekly lessons. CSV integrity errors: {integrity.Errors.Count}.");
    }

    private void VerifyCohorts(IReadOnlyList<StudentClass> groups, IReadOnlyList<Term> semesters, int teachers)
    {
        var assignments = sections.SectionsForClasses(groups.Select(item => item.Id).ToHashSet());
        if (records.CountRecords() is not { Students: 100, Courses: 90 } || faculty.Profiles().Count != 12
            || classes.Classes().Count != 10 || terms.Terms().Count != 3 || assignments.Count != 90
            || assignments.Select(item => item.CourseCode).Distinct().Count() != 90
            || assignments.GroupBy(item => item.FacultyId).Count() != teachers
            || assignments.GroupBy(item => item.FacultyId).Any(group => group.Count() is < 7 or > 8))
            throw new AcademicRuleException("Campus totals or course allocation did not match the plan.");
        foreach (var semester in semesters)
        {
            if (semester.EndDate.DayNumber - semester.LastTeachingDate.DayNumber != 10
                || schedule.Timetable(semester).Count != 30
                || groups.Any(group => assignments.Count(item => item.ClassId == group.Id && item.TermCode == semester.Code) != 3
                    || classes.ClassRoster(group.Id, 1, term: semester.Code).Items.Count != 10))
                throw new AcademicRuleException("A semester roster, schedule, or break did not match the plan.");
        }
    }
}
