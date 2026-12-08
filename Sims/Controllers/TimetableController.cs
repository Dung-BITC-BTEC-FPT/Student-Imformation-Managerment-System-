using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator + "," + Roles.Faculty + "," + Roles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TimetableController(ITermRecords terms, ISectionRecords sectionRecords, IScheduleRecords scheduling, UserManager<SimsUser> users, TimeProvider clock,
    IClassRecords classes, ICourseRecords records, AccountAdministration accounts, IConfiguration configuration)
    : Controller
{
    [HttpGet]
    public Task<IActionResult> Calendar(string? term, DateOnly? date, Guid? classId, Guid? sectionId, string? facultyId) =>
        Index(term, "month", date, classId, sectionId, facultyId, null);

    [HttpGet]
    public async Task<IActionResult> Index(string? term, string? view, DateOnly? date, Guid? classId, Guid? sectionId, string? facultyId, string? origin)
    {
        var selection = TermSelection.Load(terms, clock, term);
        if (!string.IsNullOrEmpty(term) && selection.Selected is null)
            return NotFound();

        IReadOnlyList<TimetableEntry> entries = [];
        IReadOnlyList<StudentClass>? availableClasses = null;
        if (selection.Selected is { } chosen)
        {
            if (User.IsInRole(Roles.Administrator))
            {
                availableClasses = classes.Classes(chosen.Code);
                if (ContextIsValid(origin) && origin is not null && classId is { } groupId
                    && availableClasses.Any(item => item.Id == groupId))
                {
                    ViewData["Origin"] = origin;
                    ViewData["ContextBack"] = WorkspaceLink(groupId, origin, chosen.Code);
                }
                var filterClasses = availableClasses.Where(item => classId is null || item.Id == classId).Select(item => item.Id).ToArray();
                var sectionsByClass = sectionRecords.SectionsForClasses(filterClasses.ToHashSet())
                    .Where(item => item.TermCode == chosen.Code).ToLookup(item => item.ClassId);
                ViewData["Classes"] = availableClasses;
                ViewData["Sections"] = filterClasses.SelectMany(id => sectionsByClass[id]).ToArray();
                ViewData["Faculty"] = await accounts.FacultyOptionsAsync(activeOnly: false);
                ViewData["ClassId"] = classId;
                ViewData["SectionId"] = sectionId;
                ViewData["FacultyId"] = facultyId;
                entries = scheduling.Timetable(chosen).Where(item => (classId is null || item.Section.Section.ClassId == classId)
                    && (sectionId is null || item.Section.Section.Id == sectionId)
                    && (string.IsNullOrEmpty(facultyId) || item.Section.Section.FacultyId == facultyId)).ToArray();
            }
            else if (User.IsInRole(Roles.Faculty) && User.TeachingId() is { } assignedId)
                entries = scheduling.Timetable(chosen, facultyId: assignedId)
                    .Where(item => (classId is null || item.Section.Section.ClassId == classId) && (sectionId is null || item.Section.Section.Id == sectionId)).ToArray();
            else if (User.IsInRole(Roles.Student) && (await users.GetUserAsync(User))?.StudentId is { } studentId)
                entries = scheduling.Timetable(chosen, studentId: studentId)
                    .Where(item => sectionId is null || item.Section.Section.Id == sectionId).ToArray();
        }

        var month = string.Equals(view, "month", StringComparison.OrdinalIgnoreCase) && selection.Selected is { } monthTerm
            ? CalendarMonth.Build(monthTerm, date ?? DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow())), entries)
            : null;
        ViewData["ClassId"] = classId;
        ViewData["SectionId"] = sectionId;
        if (selection.Selected is { } displayed)
        {
            var visibleIds = entries.Select(item => item.Section.Section.ClassId).ToHashSet();
            ViewData["ClassNames"] = (availableClasses ?? classes.Classes(displayed.Code)).Where(item => visibleIds.Contains(item.Id))
                .ToDictionary(item => item.Id, item => item.Name);
        }
        if (User.IsInRole(Roles.Administrator))
            ViewData["FacultyNames"] = ((IReadOnlyList<FacultyOption>?)ViewData["Faculty"] ?? [])
                .ToDictionary(item => item.Id, item => item.Name);
        return View("Index", new TimetablePage(selection, entries, month));
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public async Task<IActionResult> CreateSchedule(string? term, Guid? classId, Guid? sectionId, string? view, DateOnly? date, string? origin = null)
    {
        if (classId is null && sectionId is { } selected && sectionRecords.FindSection(selected) is { } section
            && (string.IsNullOrEmpty(term) || section.TermCode.Equals(term, StringComparison.OrdinalIgnoreCase)))
        {
            classId = section.ClassId;
            term = section.TermCode;
        }
        if (!ContextIsValid(origin) || (origin is not null && classId is null)) return BadRequest();
        if (origin is not null && classId is { } fixedId
            && (term is null || !classes.Classes(term).Any(item => item.Id == fixedId)
                || (sectionId is { } subjectId && (sectionRecords.FindSection(subjectId) is not { } subject
                    || subject.ClassId != fixedId || !subject.TermCode.Equals(term, StringComparison.OrdinalIgnoreCase)))))
            return BadRequest();
        return await CreateForm(new() { TermCode = term, ClassId = classId, SectionId = sectionId }, view, date, origin);
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public async Task<IActionResult> ScheduleOptions(string? term, Guid? classId, Guid? sectionId) =>
        Json(await LoadChoices(new() { TermCode = term, ClassId = classId, SectionId = sectionId }));

    [Authorize(Roles = Roles.Administrator)]
    [HttpPost]
    public async Task<IActionResult> CreateSchedule(CreateMeetingInput input, bool refresh, string? view, DateOnly? date, string? origin = null)
    {
        if (!ContextIsValid(origin) || (origin is not null && input.ClassId is null)) return BadRequest();
        if (refresh)
        {
            ModelState.Clear();
            return await CreateForm(input, view, date, origin);
        }

        var group = input.ClassId is { } groupId ? classes.FindClass(groupId) : null;
        var section = input.SectionId is { } sectionId ? sectionRecords.FindSection(sectionId) : null;
        var term = input.TermCode is { } code ? terms.FindTerm(code) : null;
        if (term is null)
            ModelState.AddModelError(nameof(input.TermCode), "Choose an existing academic term.");
        else if (group is null || !classes.Classes(term.Code).Any(item => item.Id == group.Id))
            ModelState.AddModelError(nameof(input.ClassId), "Choose a class in the selected term.");
        else if (section is null || section.ClassId != group.Id || section.TermCode != term.Code)
            ModelState.AddModelError(nameof(input.SectionId), "Choose a subject in the selected class.");

        if (ModelState.IsValid && section is not null)
        {
            try { return Save(section, input, null, view, date, origin); }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        return await CreateForm(input, view, date, origin);
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public IActionResult Meeting(Guid id, Guid? meetingId, string? view, DateOnly? date, string? origin = null)
    {
        if (!ContextIsValid(origin)) return BadRequest();
        if (sectionRecords.FindSection(id) is not { } section)
            return NotFound();

        if (meetingId is null)
            return RedirectToAction(nameof(CreateSchedule), new { term = section.TermCode, classId = section.ClassId, sectionId = section.Id, view, date, origin });
        var existing = scheduling.MeetingsFor(id).FirstOrDefault(meeting => meeting.Id == meetingId);
        return existing is null ? NotFound()
            : MeetingForm(section, new() { Day = existing.Day, Start = existing.Start, End = existing.End, Room = existing.Room },
                meetingId, view, date, origin);
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpPost]
    public IActionResult Meeting([FromRoute] Guid id, Guid? meetingId, MeetingInput input, string? view, DateOnly? date, string? origin = null)
    {
        if (!ContextIsValid(origin)) return BadRequest();
        if (sectionRecords.FindSection(id) is not { } section)
            return NotFound();

        if (ModelState.IsValid)
        {
            try { return Save(section, input, meetingId, view, date, origin); }
            catch (AcademicRuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }
        return MeetingForm(section, input, meetingId, view, date, origin);
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpPost]
    public IActionResult RemoveMeeting([FromRoute] Guid id, Guid meetingId, string? view, DateOnly? date, string? origin = null)
    {
        if (!ContextIsValid(origin)) return BadRequest();
        if (sectionRecords.FindSection(id) is not { } section)
            return NotFound();
        try { scheduling.RemoveMeeting(id, meetingId); TempData["Message"] = "Meeting removed."; }
        catch (AcademicRuleException error) { TempData["Error"] = error.Message; }
        return ReturnToTimetable(section, view, date, origin);
    }

    private IActionResult Save(Section section, MeetingInput input, Guid? meetingId, string? view, DateOnly? date, string? origin = null)
    {
        if (!RoomsFor(section.Id).Contains(input.Room.Trim(), StringComparer.OrdinalIgnoreCase))
            throw new AcademicRuleException("Choose a configured room.");
        var meeting = new ClassMeeting(meetingId ?? Guid.NewGuid(), section.Id, input.Day!.Value,
            input.Start!.Value, input.End!.Value, input.Room.Trim());
        scheduling.SaveMeeting(meeting, editing: meetingId.HasValue);
        TempData["Message"] = meetingId.HasValue ? "Meeting updated." : "Meeting added.";
        return ReturnToTimetable(section, view, date, origin);
    }

    private static bool ContextIsValid(string? origin) => origin is null or "setup" or "subjects" or "class";

    private string? WorkspaceLink(Guid id, string origin, string? term)
    {
        var selected = classes.FindClass(id)?.StartTermCode == term ? null : term;
        return origin == "setup" ? Url.Action("ArrangeTimetable", "Classes", new { id, term = selected })
            : Url.Action("Details", "Classes", new { id, term = selected, tab = origin == "subjects" ? "sections" : "schedule" });
    }

    private IActionResult ReturnToTimetable(Section section, string? view, DateOnly? date, string? origin)
    {
        if (origin is not null && WorkspaceLink(section.ClassId, origin, section.TermCode) is { } link)
            return LocalRedirect(link);
        return RedirectToAction(nameof(Index), new { term = section.TermCode, classId = section.ClassId, sectionId = section.Id,
            facultyId = Request.Query["facultyId"].ToString() == section.FacultyId ? section.FacultyId : null, view, date });
    }

    private IActionResult MeetingForm(Section section, MeetingInput input, Guid? meetingId, string? view, DateOnly? date, string? origin = null)
    {
        ViewData["Section"] = section;
        ViewData["MeetingId"] = meetingId;
        ViewData["Rooms"] = RoomsFor(section.Id);
        ViewData["Course"] = records.FindCourse(section.CourseCode)?.Title ?? section.CourseCode;
        ViewData["ReturnView"] = view;
        ViewData["ReturnDate"] = date;
        ViewData["ReturnFaculty"] = Request.Query["facultyId"].ToString();
        ViewData["Origin"] = origin;
        ViewData["ContextBack"] = origin is null ? null : WorkspaceLink(section.ClassId, origin, section.TermCode);
        return View(nameof(Meeting), input);
    }

    private async Task<IActionResult> CreateForm(CreateMeetingInput input, string? view, DateOnly? date, string? origin = null)
    {
        var choices = await LoadChoices(input);
        ViewData["Choices"] = choices;
        ViewData["Terms"] = terms.Terms();
        ViewData["Rooms"] = choices.Rooms;
        ViewData["ReturnView"] = view;
        ViewData["ReturnDate"] = date;
        ViewData["ReturnFaculty"] = Request.Query["facultyId"].ToString();
        if (origin is not null && input.ClassId is { } classId && classes.FindClass(classId) is { } group)
        {
            ViewData["Origin"] = origin;
            ViewData["FixedClass"] = group;
            ViewData["ContextBack"] = WorkspaceLink(classId, origin, input.TermCode);
        }
        return View(nameof(CreateSchedule), input);
    }

    private async Task<ScheduleChoices> LoadChoices(CreateMeetingInput input)
    {
        var term = input.TermCode is { } code ? terms.FindTerm(code) : null;
        var groups = term is null ? [] : classes.Classes(term.Code);
        var group = groups.FirstOrDefault(item => item.Id == input.ClassId);
        var sections = group is null ? [] : sectionRecords.SectionsForClasses([group.Id]).Where(item => item.TermCode == term!.Code).ToArray();
        var section = sections.FirstOrDefault(item => item.Id == input.SectionId);
        var faculty = section is null ? null : (await accounts.FacultyOptionsAsync(false)).FirstOrDefault(item => item.Id == section.FacultyId);
        var guidance = term is null ? "Select an academic term."
            : groups.Count == 0 ? "No classes are available in this term. Create a class first."
            : group is null ? "Select a class."
            : sections.Length == 0 ? "This class has no sections in the selected semester. Assign subjects and teachers first."
            : section is null ? "Select a subject." : "";
        input.TermCode = term?.Code;
        input.ClassId = group?.Id;
        input.SectionId = section?.Id;
        return new(groups.Select(item => new ScheduleOption(item.Id.ToString(), $"{item.Code} · {item.Name}")).ToArray(),
            sections.Select(item => new ScheduleOption(item.Id.ToString(), $"{item.Code} · {item.CourseCode}")).ToArray(),
            section is null ? null : records.FindCourse(section.CourseCode)?.Title ?? section.CourseCode,
            section is null ? null : faculty?.Name ?? faculty?.Email ?? "Faculty account unavailable", RoomsFor(section?.Id), guidance);
    }

    private string[] RoomsFor(Guid? sectionId) => (configuration.GetSection("Timetable:Rooms").Get<string[]>()
        ?? ["Room A", "Room B", "Room C", "Lab 01", "Lab 02"])
        .Concat(sectionId is { } id ? scheduling.MeetingsFor(id).Select(item => item.Room) : [])
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
}
