using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

[Route("account")]
public class AccountController(
    AppDbContext db, AppClock clock, FileStorage files, IPasswordHasher<Organization> hasher) : Controller
{
    [HttpGet("signup")]
    public IActionResult SignUp() => View(new SignUpForm());

    [HttpPost("signup"), EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> SignUp(SignUpForm form)
    {
        var email = form.Email?.Trim().ToLowerInvariant() ?? "";
        if (await db.Organizations.AnyAsync(o => o.Email == email))
            ModelState.AddModelError(nameof(form.Email), "An organization with this email already exists.");
        if (!ModelState.IsValid) return View(form);

        var organization = new Organization
        {
            Name = form.Name.Trim(), Email = email, Phone = form.Phone.Trim(),
            Description = form.Description?.Trim(), CreatedAtUtc = clock.UtcNow
        };
        organization.PasswordHash = hasher.HashPassword(organization, form.Password);
        try
        {
            organization.LogoPath = await files.ReplaceImageAsync(null, form.LogoFile);
        }
        catch (UploadException ex)
        {
            ModelState.AddModelError(nameof(form.LogoFile), ex.Message);
            return View(form);
        }

        db.Organizations.Add(organization);
        await db.SaveChangesAsync();
        await Auth.SignInAsync(HttpContext, organization.Id, organization.Name, Roles.Organization);
        TempData["Success"] = $"Welcome, {organization.Name}! Create your first event to get started.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost("login"), EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);

        var email = form.Email.Trim().ToLowerInvariant();
        var organization = await db.Organizations.FirstOrDefaultAsync(o => o.Email == email);
        // One message for both cases, so the form does not reveal which emails are registered.
        if (organization is null ||
            hasher.VerifyHashedPassword(organization, organization.PasswordHash, form.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Incorrect email or password.");
            return View(form);
        }
        if (!organization.IsActive)
        {
            ModelState.AddModelError("", "This organization has been deactivated. Please contact the platform admin.");
            return View(form);
        }

        await Auth.SignInAsync(HttpContext, organization.Id, organization.Name, Roles.Organization);
        // IsLocalUrl stops a crafted link from sending the user to another site after login.
        return Url.IsLocalUrl(form.ReturnUrl) ? Redirect(form.ReturnUrl) : RedirectToAction("Index", "Dashboard");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
