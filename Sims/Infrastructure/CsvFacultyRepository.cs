using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed partial class CsvFacultyRepository(CsvAcademicStore store) : IFacultyRecords
{
    public IReadOnlyList<FacultyProfile> Profiles() => store.Faculty.Read().ToArray();

    public FacultyProfile? Find(string id) => store.Faculty.Read().FirstOrDefault(item => Same(item.Id, id));

    public void Save(FacultyProfile profile, bool editing)
    {
        using var gate = store.Writes.Acquire();
        Save(profile, editing, Profiles());
    }

    public FacultyProfile CreateWithNextId(FacultyProfile profile)
    {
        using var gate = store.Writes.Acquire();
        var records = Profiles();
        var highest = records.Select(item => item.Id.Length > 1 && char.ToUpperInvariant(item.Id[0]) == 'F'
            && int.TryParse(item.Id.AsSpan(1), out var number) && number is > 0 and < int.MaxValue - 1 ? number : 0).DefaultIfEmpty().Max();
        var next = profile with { Id = $"F{highest + 1:D2}" };
        Save(next, editing: false, records);
        return next;
    }

    private void Save(FacultyProfile profile, bool editing, IReadOnlyList<FacultyProfile> records)
    {
        if (editing != records.Any(item => Same(item.Id, profile.Id)))
            throw new AcademicRuleException(editing ? "This faculty profile is unavailable." : "This Faculty ID already exists.");
        var error = Validate(profile);
        if (error is not null) throw new AcademicRuleException(error);
        if (records.Any(item => !Same(item.Id, profile.Id) && Same(item.Email, profile.Email)))
            throw new AcademicRuleException("Another faculty profile uses this email.");
        store.Faculty.Replace(records.Where(item => !Same(item.Id, profile.Id)).Append(profile));
    }

    public void Delete(string id)
    {
        using var gate = store.Writes.Acquire();
        if (Find(id) is null) throw new AcademicRuleException("This faculty profile is unavailable.");
        if (store.Sections.Read().Any(item => Same(item.FacultyId, id)))
            throw new AcademicRuleException("This faculty profile has teaching history. Set it to Inactive to preserve those records.");
        store.Faculty.Replace(store.Faculty.Read().Where(item => !Same(item.Id, id)));
    }

    public ImportBatch<FacultyProfile> Import(ImportBatch<FacultyProfile> batch, bool commit)
    {
        using var gate = commit ? store.Writes.Acquire() : null;
        var records = Profiles();
        var ids = records.Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var emails = records.Select(item => item.Email).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var errors = batch.Issues.ToList();
        var rows = new List<ImportRow<FacultyProfile>>();
        foreach (var row in batch.Rows)
        {
            var item = row.Value;
            var reason = Validate(item) ?? (ids.Contains(item.Id) ? "This Faculty ID already exists."
                : emails.Contains(item.Email) ? "This email already exists." : null);
            if (reason is not null)
            {
                errors.Add(new(row.Line, reason));
                continue;
            }
            rows.Add(row);
            ids.Add(item.Id);
            emails.Add(item.Email);
        }
        if (commit && rows.Count > 0) store.Faculty.Replace(records.Concat(rows.Select(row => row.Value)));
        return batch with { Rows = rows, Issues = errors.OrderBy(item => item.Line).ToArray() };
    }

    private static string? Validate(FacultyProfile item) =>
        !FacultyIdPattern().IsMatch(item.Id) ? "Use 2 to 24 letters, numbers, hyphens or underscores for the Faculty ID."
        : string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 120 ? "Enter a full name up to 120 characters."
        : item.Email.Length > 256 || !new EmailAddressAttribute().IsValid(item.Email) ? "Enter a valid email."
        : !Enum.IsDefined(item.Gender) ? "Choose a supported gender." : null;

    [GeneratedRegex("^[A-Za-z0-9_-]{2,24}$")]
    private static partial Regex FacultyIdPattern();
}
