using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Identity;

internal static class AdministrationCommand
{
    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        await using var scope = app.Services.CreateAsyncScope();
        try
        {
            switch (args)
            {
                case ["verify-academic-data"]:
                    return await scope.ServiceProvider.GetRequiredService<AcademicDataVerifier>()
                        .RunAsync(scope.ServiceProvider.GetRequiredService<IdentityDatabase>(), Console.Out);
                case ["seed-campus-2026"]:
                    var staging = app.Configuration["AcademicData:Path"];
                    if (!app.Environment.IsDevelopment() || string.IsNullOrWhiteSpace(staging) || !Path.IsPathFullyQualified(staging)
                        || !string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(staging)), "Campus2026Data", StringComparison.OrdinalIgnoreCase)
                        || Directory.Exists(staging) && Directory.EnumerateFileSystemEntries(staging).Any())
                        throw new AcademicRuleException("Seed Campus 2026 into an empty folder named Campus2026Data in Development.");
                    scope.ServiceProvider.GetRequiredService<Campus2026Seeder>().Run(Console.Out);
                    return 0;
                case ["seed-demo"]:
                    if (!app.Environment.IsDevelopment() || app.Configuration["AcademicData:Path"] is not { Length: > 0 } configured
                        || !string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(configured)), "SimsDemoData", StringComparison.OrdinalIgnoreCase)
                        || !IsDemoDatabase(scope.ServiceProvider.GetRequiredService<IdentityDatabase>().Database.GetDbConnection().Database))
                        throw new AcademicRuleException("Use Development, a dedicated SimsDemoData folder, and the SimsIdentity_Demo database.");
                    var demoPath = Path.GetFullPath(configured, app.Environment.ContentRootPath);
                    await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().RunAsync(demoPath, ReadProvisioningPassword());
                    return 0;
                case ["migrate-academic-data"]:
                    var migrationPath = Path.GetFullPath(app.Configuration["AcademicData:Path"] ?? "App_Data", app.Environment.ContentRootPath);
                    if (CsvMigrationService.HasLegacySections(migrationPath))
                    {
                        var users = scope.ServiceProvider.GetRequiredService<UserManager<SimsUser>>();
                        foreach (var id in CsvMigrationService.ReadLegacySections(migrationPath).Select(item => item.FacultyId).Distinct())
                            if (await users.FindByIdAsync(id) is not { } faculty || !await users.IsInRoleAsync(faculty, Roles.Faculty))
                                throw new AcademicRuleException("An existing section refers to an unknown Faculty account. Check the configured Identity database before migrating.");
                    }
                    var csv = scope.ServiceProvider.GetRequiredService<CsvAcademicStore>();
                    await scope.ServiceProvider.GetRequiredService<AccountAdministration>().MigrateFacultyAsync(new CsvMigrationService(csv).UpgradeAcademicLifecycle);
                    Console.WriteLine($"Academic lifecycle schema ready. Classes: {csv.Classes.Read().Count()}.");
                    return 0;
                case ["init-identity"]:
                    await scope.ServiceProvider.GetRequiredService<AccountAdministration>().InitializeAsync();
                    Console.WriteLine("The Identity database and all three roles are ready.");
                    return 0;
                case ["create-user", var role, var email] when role != Roles.Student:
                    await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
                        .ProvisionAsync(role, email, ReadProvisioningPassword(), null, mustChangePassword: role == Roles.Faculty, createFacultyProfile: role == Roles.Faculty);
                    break;
                case ["create-user", Roles.Faculty, var email, var facultyId]:
                    await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
                        .ProvisionAsync(Roles.Faculty, email, ReadProvisioningPassword(), null, mustChangePassword: true, facultyId: facultyId);
                    break;
                case ["create-user", Roles.Student, var email, var studentId]:
                    await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
                        .ProvisionAsync(Roles.Student, email, ReadProvisioningPassword(), studentId, mustChangePassword: true);
                    break;
                default:
                    Console.Error.WriteLine("Usage: init-identity, create-user <Role> <Email> [ProfileId], migrate-academic-data, verify-academic-data, seed-campus-2026, or seed-demo");
                    return 1;
            }

            Console.WriteLine("Account created.");
            return 0;
        }
        catch (AcademicRuleException error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    private static bool IsDemoDatabase(string name) => name.Equals("SimsIdentity_Demo", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("SimsIdentity_Demo_", StringComparison.OrdinalIgnoreCase);

    private static string ReadProvisioningPassword()
    {
        if (Environment.GetEnvironmentVariable("SIMS_PROVISION_PASSWORD") is { Length: > 0 } password)
            return password;
        if (Console.IsInputRedirected)
            throw new AcademicRuleException("Enter the password in an interactive terminal.");

        Console.Write("Password: ");
        var input = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;
            if (key.Key == ConsoleKey.Backspace && input.Length > 0)
                input.Length--;
            if (!char.IsControl(key.KeyChar))
                input.Append(key.KeyChar);
        }

        Console.WriteLine();
        return input.ToString();
    }
}
