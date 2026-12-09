using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sims.Academics;
using Sims.Application;
using Sims.Identity;
using Sims.Infrastructure;

var administration = args.FirstOrDefault() is "init-identity" or "create-user" or "seed-demo" or "seed-campus-2026" or "migrate-academic-data" or "verify-academic-data";
await using var app = SimsApplication.Build(new WebApplicationOptions
{
    Args = administration ? [] : args
}, allowLegacyMigration: args.FirstOrDefault() == "migrate-academic-data",
    verifyAcademicData: args.FirstOrDefault() == "verify-academic-data");
if (administration)
    return await AdministrationCommand.RunAsync(app, args);

app.Services.GetRequiredService<CsvAssessmentRepository>().RecoverInterruptedWrites();
await app.RunAsync();
return 0;

public static class SimsApplication
{
    public static WebApplication Build(WebApplicationOptions options,
        Action<WebApplicationBuilder>? configure = null, bool allowLegacyMigration = false, bool verifyAcademicData = false)
    {
        var builder = WebApplication.CreateBuilder(options);
        configure?.Invoke(builder);
        if (verifyAcademicData)
            builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
        var connection = builder.Configuration.GetConnectionString("Identity")
            ?? throw new InvalidOperationException("The ConnectionStrings:Identity setting is missing.");

        builder.Services.AddDbContext<IdentityDatabase>(database => database.UseSqlServer(connection));
        builder.Services.AddIdentity<SimsUser, IdentityRole>(identity =>
        {
            identity.User.RequireUniqueEmail = true;
            identity.Password.RequiredLength = 12;
            identity.Lockout.MaxFailedAccessAttempts = 5;
            identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<IdentityDatabase>().AddDefaultTokenProviders();
        builder.Services.ConfigureApplicationCookie(cookie =>
        {
            cookie.Cookie.Name = "__Host-Sims";
            cookie.Cookie.Path = "/";
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SameSite = SameSiteMode.Lax;
            cookie.LoginPath = "/Account/Login";
            cookie.AccessDeniedPath = "/Account/Denied";
            cookie.ExpireTimeSpan = TimeSpan.FromHours(2);
            cookie.SlidingExpiration = false;
            cookie.Events.OnValidatePrincipal = async context =>
            {
                // Reject sessions issued by the retired email-code flow before Identity can refresh their claims.
                if (context.Principal?.HasClaim(ClaimTypes.AuthenticationMethod, "sims-email-code") == true)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    return;
                }

                await SecurityStampValidator.ValidatePrincipalAsync(context);
            };
        });
        builder.Services.AddAntiforgery(antiforgery =>
            antiforgery.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        builder.Services.AddLocalization();
        builder.Services.AddControllersWithViews(mvc => mvc.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        builder.Services.AddSingleton(TimeProvider.System);
        var folder = builder.Configuration["AcademicData:Path"] ?? "App_Data";
        var dataPath = Path.GetFullPath(folder, builder.Environment.ContentRootPath);
        var webRoot = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
        var relative = Path.GetRelativePath(webRoot, dataPath);
        if (!Path.IsPathRooted(relative) && relative != ".."
            && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("AcademicData:Path must be outside the web root.");
        builder.Services.AddSingleton(_ =>
            new CsvAcademicStore(dataPath,
                allowLegacyMigration,
                initialize: !verifyAcademicData));
        builder.Services.AddSingleton<CsvAcademicQueries>();
        builder.Services.AddSingleton<IAcademicRecords, CsvAcademicRepository>();
        builder.Services.AddSingleton<IStudentDirectory>(services => services.GetRequiredService<IAcademicRecords>());
        builder.Services.AddSingleton<IStudentRecords>(services => services.GetRequiredService<IAcademicRecords>());
        builder.Services.AddSingleton<ICourseRecords>(services => services.GetRequiredService<IAcademicRecords>());
        builder.Services.AddSingleton<IProgramRecords>(services => services.GetRequiredService<IAcademicRecords>());
        builder.Services.AddSingleton<IStudentImport>(services => services.GetRequiredService<IAcademicRecords>());
        builder.Services.AddSingleton<IFacultyRecords, CsvFacultyRepository>();
        builder.Services.AddSingleton<ITermRecords, CsvTermRepository>();
        builder.Services.AddSingleton<IClassRecords, CsvClassRepository>();
        builder.Services.AddSingleton<ISectionRecords, CsvSectionRepository>();
        builder.Services.AddSingleton<IScheduleRecords, CsvScheduleRepository>();
        builder.Services.AddSingleton<IAttendanceRecords, CsvAttendanceRepository>();
        builder.Services.AddSingleton<IAcademicResults, CsvAcademicResults>();
        var maxUpload = builder.Configuration.GetValue("Assessment:MaxUploadBytes", PrivateAssessmentFiles.DefaultMaxBytes);
        if (maxUpload is < 1024 * 1024 or > 50 * 1024 * 1024)
            throw new InvalidOperationException("Assessment:MaxUploadBytes must be between 1 and 50 MB.");
        builder.Services.AddSingleton(new PrivateAssessmentFiles(Path.Combine(dataPath, "assessment-files"), maxUpload));
        builder.Services.AddSingleton(services => new CsvAssessmentRepository(services.GetRequiredService<CsvAcademicStore>(),
            services.GetRequiredService<CsvAcademicQueries>(), services.GetRequiredService<ISectionRecords>(),
            services.GetRequiredService<PrivateAssessmentFiles>(), services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<ILogger<CsvAssessmentRepository>>()));
        builder.Services.AddSingleton<IAssessmentQueries>(services => services.GetRequiredService<CsvAssessmentRepository>());
        builder.Services.AddSingleton<IAssessmentCommands>(services => services.GetRequiredService<CsvAssessmentRepository>());
        builder.Services.AddSingleton<AcademicDataVerifier>();
        builder.Services.AddScoped<AccountAdministration>();
        builder.Services.AddScoped<ClassWorkspaceQuery>();
        builder.Services.AddScoped<DashboardWorkQuery>();
        builder.Services.AddScoped<DemoDataSeeder>();
        builder.Services.AddScoped<Campus2026Seeder>();
        builder.Services.AddSingleton<ImportPreviews>();
        builder.Services.AddSingleton<BatchImportWorkflow>();
        builder.Services.AddSingleton<StudentReportCreator, ExcelStudentReportCreator>();
        builder.Services.AddSingleton<StudentReportCreator, PdfStudentReportCreator>();
        builder.Services.AddScoped<IStudentReportService, StudentReportService>();
        builder.Services.AddScoped<IStudentRecordService, StudentRecordService>();

        var app = builder.Build();
        app.UseExceptionHandler("/Home/Error");
        if (!app.Environment.IsDevelopment())
            app.UseHsts();
        app.UseHttpsRedirection();
        app.UseStaticFiles();
        var culture = CultureInfo.GetCultureInfo("en-US");
        app.UseRequestLocalization(new RequestLocalizationOptions
        {
            DefaultRequestCulture = new(culture),
            SupportedCultures = [culture],
            SupportedUICultures = [culture]
        });
        app.UseRouting();
        app.UseAuthentication();
        app.UseMiddleware<AccountSession>();
        app.UseAuthorization();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        return app;
    }
}
