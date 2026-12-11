using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

[Route("admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController(AppDbContext db, IPasswordHasher<AdminUser> hasher) : Controller
{
    [HttpGet("login"), AllowAnonymous]
    public IActionResult Login() => View(new LoginForm());

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var email = form.Email.Trim().ToLowerInvariant();
        var admin = await db.AdminUsers.FirstOrDefaultAsync(a => a.Email == email);
        if (admin is null ||
            hasher.VerifyHashedPassword(admin, admin.PasswordHash, form.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Incorrect email or password.");
            return View(form);
        }
        await Auth.SignInAsync(HttpContext, admin.Id, "Platform admin", Roles.Admin);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var rows = await db.Organizations.OrderBy(o => o.Name)
            .Select(o => new AdminOrganizationRow(o.Id, o.Name, o.Email, o.IsActive, o.Events.Count, o.Events.Sum(e => e.RegisteredCount)))
            .ToListAsync();
        return View(new AdminDashboardModel(rows.Count, rows.Sum(r => r.Events), rows.Sum(r => r.Registrations), rows));
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events(string? search)
    {
        var query = db.Events.AsNoTracking().Include(e => e.Organization).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.Name.Contains(search) || e.Organization.Name.Contains(search));
        return View(new AdminEventsModel(await query.OrderByDescending(e => e.CreatedAtUtc).Take(200).ToListAsync(), search));
    }

    [HttpPost("organizations/{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        if (await db.Organizations.FindAsync(id) is not Organization organization) return NotFound();
        organization.IsActive = active;
        await db.SaveChangesAsync();
        TempData["Success"] = $"{organization.Name} is now {(active ? "active" : "deactivated")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("events/{id:int}/takedown")]
    public async Task<IActionResult> SetTakenDown(int id, bool takenDown)
    {
        if (await db.Events.FindAsync(id) is not Event ev) return NotFound();
        ev.IsTakenDown = takenDown;
        await db.SaveChangesAsync();
        TempData["Success"] = $"\"{ev.Name}\" was {(takenDown ? "taken down" : "restored")}.";
        return RedirectToAction(nameof(Events));
    }
}
