using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sims.Academics;
using Sims.Models;

namespace Sims.Identity;

public sealed class AccountAdministration(
    IdentityDatabase database,
    RoleManager<IdentityRole> roles,
    UserManager<SimsUser> users,
    IAcademicRecords records,
    ISectionRecords sections,
    IFacultyRecords faculty)
{
    private const string StudentAccountsLock = "SIMS.StudentAccounts";
    private const string FacultyAssignmentsLock = "SIMS.FacultyAssignments";

    public async Task InitializeAsync()
    {
        await database.Database.MigrateAsync();
        foreach (var role in Roles.All)
        {
            if (!await roles.RoleExistsAsync(role))
                EnsureSuccess(await roles.CreateAsync(new IdentityRole(role)));
        }
    }

    public async Task ProvisionAsync(string role, string email, string password, string? studentId,
        string? fullName = null, bool mustChangePassword = false, string? facultyId = null, bool createFacultyProfile = false)
    {
        if (!Roles.All.Contains(role))
            throw new AcademicRuleException("Invalid role.");

        await using var transaction = await database.Database.BeginTransactionAsync();
        if (role == Roles.Student)
        {
            await LockAcademicReferenceAsync(StudentAccountsLock);
            var student = studentId is null ? null : records.FindStudent(studentId);
            studentId = (student ?? throw new AcademicRuleException("Register the student before creating their account.")).Id;

            if (await users.Users.AnyAsync(user => user.StudentId == studentId))
                throw new AcademicRuleException("This student record is already linked to an account.");
        }
        else if (studentId is not null)
        {
            throw new AcademicRuleException("A student ID can only be linked to a Student account.");
        }
        if (facultyId is not null && role != Roles.Faculty)
            throw new AcademicRuleException("A Faculty ID can only be linked to a Faculty account.");
        if (role == Roles.Faculty)
        {
            await LockAcademicReferenceAsync(FacultyAssignmentsLock);
            if (facultyId is not null)
            {
                var profile = faculty.Find(facultyId);
                if (profile?.IsActive != true || await users.Users.AnyAsync(user => user.FacultyId == profile.Id))
                    throw new AcademicRuleException("Choose an active faculty profile that does not already have an account.");
                facultyId = profile.Id;
            }
        }

        var account = new SimsUser
        {
            UserName = email.Trim(), Email = email.Trim(), StudentId = studentId, FacultyId = facultyId,
            FullName = fullName?.Trim(), MustChangePassword = mustChangePassword
        };
        try
        {
            EnsureSuccess(await users.CreateAsync(account, password));
            EnsureSuccess(await users.AddToRoleAsync(account, role));
            if (role == Roles.Faculty && facultyId is null && createFacultyProfile)
            {
                var profile = faculty.CreateWithNextId(new("", account.FullName ?? account.Email!, account.Email!, ProfileGender.NotSpecified));
                account.FacultyId = profile.Id;
                EnsureSuccess(await users.UpdateAsync(account));
            }
            await transaction.CommitAsync();
        }
        catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            throw new AcademicRuleException("An account already uses this email or linked profile.");
        }
        finally
        {
            database.ChangeTracker.Clear();
        }
    }

    public async Task<AccountList> SearchAsync(string? query, string? roleName, bool? isActive, int page)
    {
        const int size = 25;
        page = Math.Clamp(page, 1, int.MaxValue / size);
        var filtered = from user in database.Users.AsNoTracking()
            join membership in database.UserRoles on user.Id equals membership.UserId
            join role in database.Roles on membership.RoleId equals role.Id
            where role.Name == Roles.Student || role.Name == Roles.Faculty || role.Name == Roles.Administrator
            select new
            {
                user.Id, user.FullName, Email = user.Email ?? "", Name = user.FullName ?? user.UserName ?? "",
                Role = role.Name!, user.StudentId, user.FacultyId, user.IsActive, user.MustChangePassword
            };
        if (!string.IsNullOrWhiteSpace(query))
        {
            var value = query.Trim();
            filtered = filtered.Where(row => row.Email.Contains(value) || row.Name.Contains(value)
                || (row.StudentId != null && row.StudentId.Contains(value))
                || (row.FacultyId != null && row.FacultyId.Contains(value))
                || (roleName == Roles.Faculty && row.Id.Contains(value)));
        }
        if (!string.IsNullOrEmpty(roleName))
            filtered = filtered.Where(row => row.Role == roleName);
        if (isActive.HasValue)
            filtered = filtered.Where(row => row.IsActive == isActive.Value);
        var items = await filtered.OrderBy(row => row.Email).ThenBy(row => row.Id)
            .Skip((page - 1) * size).Take(size + 1)
            .Select(row => new ManagedAccount(row.Id, row.Email, row.Name, row.Role, row.StudentId, row.IsActive,
                row.MustChangePassword, row.FullName, row.FacultyId))
            .ToListAsync();
        var hasNext = items.Count > size;
        if (hasNext)
            items.RemoveAt(size);
        return new(new(items, page, hasNext), query, roleName, isActive);
    }

    public async Task<NewAccountCredential> IssueAsync(UserAccountInput input)
    {
        if (input.Role is not (Roles.Student or Roles.Faculty))
            throw new AcademicRuleException("Choose Student or Faculty.");
        var password = TemporaryPassword();
        await ProvisionAsync(input.Role, input.Email, password, input.StudentId, input.FullName, mustChangePassword: true,
            facultyId: input.FacultyId, createFacultyProfile: true);
        return new(input.Email.Trim(), password);
    }

    public async Task<Page<Student>> UnlinkedAsync(string? query, int page)
    {
        var ids = await users.Users.AsNoTracking().Where(user => user.StudentId != null).Select(user => user.StudentId!).ToListAsync();
        return records.FindUnlinkedStudents(query, page, ids.ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    public async Task<ImportBatch<UserAccountInput>> PreviewAsync(ImportBatch<UserAccountInput> batch)
    {
        var candidates = await users.Users.AsNoTracking().Select(user => new { user.NormalizedEmail, user.StudentId, user.FacultyId }).ToListAsync();
        var emails = candidates.Where(user => user.NormalizedEmail is not null).Select(user => user.NormalizedEmail!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var assigned = candidates.Where(user => user.StudentId is not null).Select(user => user.StudentId!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var studentIds = records.ExportStudents().Select(student => student.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var facultyIds = faculty.Profiles().Where(item => item.IsActive).Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var linkedFaculty = candidates.Where(item => item.FacultyId is not null).Select(item => item.FacultyId!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var accepted = new List<ImportRow<UserAccountInput>>();
        var issues = batch.Issues.ToList();
        foreach (var row in batch.Rows)
        {
            var item = row.Value;
            var reason = item.Role switch
            {
                Roles.Student when string.IsNullOrEmpty(item.StudentId) || !studentIds.Contains(item.StudentId)
                    => "Enter an existing student ID.",
                Roles.Student when assigned.Contains(item.StudentId!) => "This student already has an account.",
                Roles.Student when item.FacultyId is not null => "Leave FacultyId empty for a Student account.",
                Roles.Faculty when !string.IsNullOrEmpty(item.StudentId) => "Leave StudentId empty for a Faculty account.",
                Roles.Faculty when item.FacultyId is not null && !facultyIds.Contains(item.FacultyId) => "Enter an existing, active faculty ID.",
                Roles.Faculty when item.FacultyId is not null && linkedFaculty.Contains(item.FacultyId) => "This faculty profile already has an account.",
                not (Roles.Student or Roles.Faculty) => "Choose Student or Faculty.",
                _ when emails.Contains(item.Email) => "This email appears more than once or already has an account.",
                _ => null
            };
            if (reason is not null)
            {
                issues.Add(new(row.Line, reason));
                continue;
            }
            accepted.Add(row);
            emails.Add(item.Email);
            if (item.StudentId is not null)
                assigned.Add(item.StudentId);
            if (item.FacultyId is not null)
                linkedFaculty.Add(item.FacultyId);
        }
        return batch with { Rows = accepted, Issues = issues.OrderBy(issue => issue.Line).ToArray() };
    }

    public async Task<AccountImportResult> IssueBatchAsync(ImportBatch<UserAccountInput> batch)
    {
        var credentials = new List<NewAccountCredential>();
        var issues = batch.Issues.ToList();
        foreach (var row in batch.Rows)
        {
            try
            {
                credentials.Add(await IssueAsync(row.Value));
            }
            catch (AcademicRuleException error)
            {
                issues.Add(new(row.Line, error.Message));
            }
        }
        return new(credentials, issues.OrderBy(issue => issue.Line).ToArray());
    }

    public async Task<NewAccountCredential> ResetAsync(string id)
    {
        var user = await FindManagedAsync(id);
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var password = TemporaryPassword();
        user.MustChangePassword = true;
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        EnsureSuccess(await users.ResetPasswordAsync(user, token, password));
        return new(user.Email ?? "", password);
    }

    public Task SetActiveAsync(string id, bool active) => WithFacultyAssignmentLockAsync(async () =>
    {
        var user = await FindManagedAsync(id);
        if (user.IsActive == active)
            return;
        user.IsActive = active;
        EnsureSuccess(await users.UpdateSecurityStampAsync(user));
    });

    public async Task<AccountToDelete> GetAccountToDeleteAsync(string id)
    {
        var user = await FindManagedAsync(id);
        return new(user.Id, user.Email ?? user.UserName ?? "");
    }

    public async Task DeleteStudentAsync(string id)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();
        await LockAcademicReferenceAsync(StudentAccountsLock);
        var student = records.FindStudent(id) ?? throw new AcademicRuleException("The student was not found.");
        if (await users.Users.AnyAsync(user => user.StudentId == student.Id))
            throw new AcademicRuleException("Delete the linked sign-in account in User accounts before deleting this student.");

        records.DeleteStudent(student.Id);
        await transaction.CommitAsync();
    }

    public Task DeleteAsync(string id) => WithFacultyAssignmentLockAsync(async () =>
    {
        var user = await FindManagedAsync(id);
        if (sections.HasFacultySections(user.Id) || user.FacultyId is { } profile && sections.HasFacultySections(profile))
            throw new AcademicRuleException("Reassign this account's class sections to another Faculty account before deleting it.");

        EnsureSuccess(await users.DeleteAsync(user));
    });

    public Task<IReadOnlyList<FacultyOption>> ActiveFacultyAsync() => FacultyOptionsAsync(activeOnly: true);

    public async Task<IReadOnlyList<FacultyOption>> FacultyOptionsAsync(bool activeOnly)
    {
        var profiles = faculty.Profiles().ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
        var accounts = await FacultyAccounts().ToArrayAsync();
        var linked = accounts.Where(item => item.FacultyId is not null).Select(item => item.FacultyId!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return accounts.Select(account =>
        {
            var profile = account.FacultyId is { } id ? profiles.GetValueOrDefault(id) : null;
            return new FacultyOption(account.FacultyId ?? account.Id, profile?.Name ?? account.FullName ?? account.Email ?? "",
                profile?.Email ?? account.Email ?? "", account.IsActive && (account.FacultyId is null || profile?.IsActive == true));
        }).Concat(profiles.Values.Where(item => !linked.Contains(item.Id)).Select(item => new FacultyOption(item.Id, item.Name, item.Email, item.IsActive)))
            .Where(item => !activeOnly || item.IsActive).OrderBy(item => item.Name).ThenBy(item => item.Id).ToArray();
    }

    public async Task<IReadOnlyList<ManagedAccount>> FacultyAccountsAsync() => await FacultyAccounts()
        .Select(user => new ManagedAccount(user.Id, user.Email ?? "", user.FullName ?? "", Roles.Faculty, null,
            user.IsActive, user.MustChangePassword, user.FullName, user.FacultyId)).ToArrayAsync();

    public Task SaveFacultyAsync(FacultyProfile profile, bool editing) => WithFacultyAssignmentLockAsync(async () =>
    {
        var previous = faculty.Find(profile.Id);
        faculty.Save(profile, editing);
        if (previous?.IsActive == true && !profile.IsActive
            && await users.Users.SingleOrDefaultAsync(user => user.FacultyId == profile.Id) is { } linked)
            EnsureSuccess(await users.UpdateSecurityStampAsync(linked));
    });

    public async Task<FacultyProfile> CreateFacultyAsync(FacultyProfile profile)
    {
        FacultyProfile? created = null;
        await WithFacultyAssignmentLockAsync(() =>
        {
            created = faculty.CreateWithNextId(profile);
            return Task.CompletedTask;
        });
        return created!;
    }

    public Task DeleteFacultyAsync(string id) => WithFacultyAssignmentLockAsync(async () =>
    {
        if (await users.Users.AnyAsync(user => user.FacultyId == id))
            throw new AcademicRuleException("Remove the linked sign-in account before deleting the faculty profile.");
        faculty.Delete(id);
    });

    internal async Task MigrateFacultyAsync(Action<IReadOnlyDictionary<string, string>> mapSections) =>
        await WithFacultyAssignmentLockAsync(async () =>
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var account in await FacultyAccounts().AsTracking().ToArrayAsync())
            {
                var profile = account.FacultyId is { } key ? faculty.Find(key)
                    : CreateProfileFor(account);
                if (profile is null)
                    throw new AcademicRuleException("A linked faculty profile is missing. Resolve the existing mapping before migration.");
                map.Add(account.Id, profile.Id);
                if (account.FacultyId is null)
                {
                    account.FacultyId = profile.Id;
                    EnsureSuccess(await users.UpdateSecurityStampAsync(account));
                }
            }
            mapSections(map);
        });

    private IQueryable<SimsUser> FacultyAccounts() => from user in database.Users.AsNoTracking()
        join membership in database.UserRoles on user.Id equals membership.UserId
        join role in database.Roles on membership.RoleId equals role.Id
        where role.Name == Roles.Faculty
        select user;

    private FacultyProfile CreateProfileFor(SimsUser user)
    {
        var id = "FAC-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.Id)))[..20];
        if (faculty.Find(id) is { } previous) return previous;
        var email = user.Email ?? throw new AcademicRuleException("A faculty account has no email.");
        if (faculty.Profiles().Any(item => string.Equals(item.Email, email, StringComparison.OrdinalIgnoreCase)))
            throw new AcademicRuleException("A faculty profile uses this email. Select its Faculty ID explicitly before linking.");
        var profile = new FacultyProfile(id, user.FullName ?? email, email, ProfileGender.NotSpecified);
        faculty.Save(profile, editing: false);
        return profile;
    }

    public Task WithActiveFacultyIdsAsync(IEnumerable<string> ids, Action assign) => WithFacultyAssignmentLockAsync(async () =>
    {
        var allowed = (await ActiveFacultyAsync()).Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        if (ids.Any(id => !allowed.Contains(id)))
            throw new AcademicRuleException("Choose an active Faculty account for each selected course.");
        assign();
    });

    private async Task WithFacultyAssignmentLockAsync(Func<Task> operation)
    {
        // Hold the same cross-process lock while checking SQL accounts and changing their CSV section references.
        await using var transaction = await database.Database.BeginTransactionAsync();
        await LockAcademicReferenceAsync(FacultyAssignmentsLock);
        await operation();
        await transaction.CommitAsync();
    }

    private async Task LockAcademicReferenceAsync(string resource)
    {
        try
        {
            await database.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource},
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51001, 'Could not lock academic references.', 1;
                """);
        }
        catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number == 51001)
        {
            throw new AcademicRuleException("Linked academic records are being updated. Try again shortly.");
        }
    }

    private async Task<SimsUser> FindManagedAsync(string id)
    {
        var account = await users.FindByIdAsync(id);
        if (account is null || await users.IsInRoleAsync(account, Roles.Administrator))
            throw new AcademicRuleException("Choose a Student or Faculty account.");
        var assignedRoles = await users.GetRolesAsync(account);
        if (!assignedRoles.Contains(Roles.Student) && !assignedRoles.Contains(Roles.Faculty))
            throw new AcademicRuleException("Choose a Student or Faculty account.");
        return account;
    }

    private static string TemporaryPassword() => "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12));

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new AcademicRuleException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
