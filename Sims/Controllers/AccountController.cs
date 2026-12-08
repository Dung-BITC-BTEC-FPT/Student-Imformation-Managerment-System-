using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(SignInManager<SimsUser> signIn,
    UserManager<SimsUser> users,
    IFacultyRecords faculty,
    IStudentDirectory records) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginInput { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        if (!ModelState.IsValid)
            return View(input);

        var user = await users.FindByNameAsync(input.Email.Trim());
        var result = user?.IsActive == true && (user.FacultyId is null || faculty.Find(user.FacultyId)?.IsActive == true)
            && (user.StudentId is null || records.FindStudent(user.StudentId)?.IsActive == true)
            ? await signIn.PasswordSignInAsync(user, input.Password, isPersistent: false, lockoutOnFailure: true)
            : Microsoft.AspNetCore.Identity.SignInResult.Failed;
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Invalid email or password, or the account is temporarily locked.");
            return View(input);
        }

        if (user!.MustChangePassword)
            return RedirectToAction(nameof(ChangePassword));

        return Url.IsLocalUrl(input.ReturnUrl)
            ? LocalRedirect(input.ReturnUrl)
            : RedirectToAction("Index", "Home");
    }

    [Authorize]
    [AllowTemporaryPassword]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var user = await users.GetUserAsync(User);
        return user is null ? Challenge() : View(new AccountSettings(user.Email ?? "", user.FullName ?? "", user.MustChangePassword));
    }

    [Authorize]
    [AllowTemporaryPassword]
    [HttpGet]
    public async Task<IActionResult> ChangePassword()
    {
        var user = await users.GetUserAsync(User);
        return user is null ? Challenge() : View(new PasswordChangeInput { IsTemporary = user.MustChangePassword });
    }

    [Authorize]
    [AllowTemporaryPassword]
    [HttpPost]
    public async Task<IActionResult> ChangePassword(PasswordChangeInput input)
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();
        input.IsTemporary = user.MustChangePassword;
        if (ModelState.IsValid)
        {
            if (input.CurrentPassword == input.NewPassword)
                ModelState.AddModelError(nameof(input.NewPassword), "Choose a password different from the current password.");
            else
            {
                user.MustChangePassword = false;
                var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
                if (result.Succeeded)
                {
                    await signIn.RefreshSignInAsync(user);
                    TempData["Message"] = "Password updated.";
                    return RedirectToAction(nameof(Settings));
                }
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
            }
        }
        return View(input);
    }

    [HttpGet]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
