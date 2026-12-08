using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Sims.Academics;

namespace Sims.Identity;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class AllowTemporaryPasswordAttribute : Attribute;

internal sealed class AccountSession(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, SignInManager<SimsUser> signIn, IFacultyRecords faculty, IStudentDirectory records)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var account = await signIn.ValidateSecurityStampAsync(context.User);
            if (account?.IsActive != true || account.FacultyId is { } profile && faculty.Find(profile)?.IsActive != true
                || account.StudentId is { } student && records.FindStudent(student)?.IsActive != true)
            {
                await signIn.SignOutAsync();
                context.User = new ClaimsPrincipal(new ClaimsIdentity());
            }
            else if (account.MustChangePassword
                && context.GetEndpoint()?.Metadata.GetMetadata<AllowTemporaryPasswordAttribute>() is null)
            {
                context.Response.Redirect(context.Request.PathBase + "/Account/ChangePassword");
                return;
            }
            else if (account.FacultyId is { } facultyId && context.User.Identity is ClaimsIdentity identity && context.User.IsInRole(Roles.Faculty))
                identity.AddClaim(new Claim(FacultyIdentity.ProfileClaim, facultyId));
        }

        await next(context);
    }
}

internal static class FacultyIdentity
{
    internal const string ProfileClaim = "sims:faculty";
    internal static string? TeachingId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ProfileClaim) ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
}
