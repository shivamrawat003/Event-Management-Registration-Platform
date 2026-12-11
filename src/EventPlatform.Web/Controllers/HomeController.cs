using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

public class HomeController(AppDbContext db, AppClock clock) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        var today = clock.Today;
        return View(await db.Events.AsNoTracking().Include(e => e.Organization)
            .Where(e => e.Status == EventStatus.Published && !e.IsTakenDown && e.Organization.IsActive && e.Date >= today)
            .OrderBy(e => e.Date).ThenBy(e => e.StartTime).Take(6).ToListAsync());
    }

    /// <summary>Shown for unhandled errors (500) and for empty error responses such as 404.</summary>
    [Route("/error/{code:int}")]
    [IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true)]
    public IActionResult Error(int code) => View(code);
}
