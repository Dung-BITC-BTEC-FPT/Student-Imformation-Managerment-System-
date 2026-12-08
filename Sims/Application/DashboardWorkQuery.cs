using Sims.Academics;
using Sims.Models;

namespace Sims.Application;

public sealed class DashboardWorkQuery(IStudentDirectory students, IProgramRecords programs, IClassRecords classes, ClassWorkspaceQuery workspace, TimeProvider clock)
{
    public async Task<DashboardWork> LoadAsync(Term? term)
    {
        var groups = term is null ? [] : classes.Classes(term.Code).Where(item => item.Status == ClassStatus.Active).ToArray();
        var summaries = await workspace.LoadAsync(
            groups, term?.Code);
        var tasks = summaries.Where(item => item.Progress.NextStep.HasValue).ToArray();
        var scope = term is null || groups.Length == 0 ? null : PlacementScope(term, groups);
        var unassigned = scope is null || scope.Programs.Count == 0 ? 0 : students.ExportStudents().Count(scope.Includes);
        return new(tasks.Take(8).ToArray(), tasks.Length, unassigned, programs.Programs().Any(item => item.IsActive));
    }

    public StudentPlacementScope PlacementScope(Term term) => PlacementScope(term, classes.Classes(term.Code).Where(item => item.Status == ClassStatus.Active).ToArray());

    private StudentPlacementScope PlacementScope(Term term, IReadOnlyList<StudentClass> groups)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        if (term.EndDate < DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow())) || groups.Count == 0)
            return new(new HashSet<string>(comparer), new HashSet<string>(comparer));
        var activePrograms = programs.Programs().Where(item => item.IsActive).Select(item => item.Code).ToHashSet(comparer);
        var eligiblePrograms = groups.Select(item => item.ProgramCode).Where(activePrograms.Contains).ToHashSet(comparer);
        return new(eligiblePrograms, classes.StudentsInClasses(groups.Select(item => item.Id).ToHashSet(), term.Code));
    }
}
