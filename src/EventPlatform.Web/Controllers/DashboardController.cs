using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

[Route("dashboard")]
public class DashboardController(AppDbContext db, AppClock clock) : OrganizerController(db)
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var events = await Db.Events.AsNoTracking().Include(e => e.TicketCategories)
            .Where(e => e.OrganizationId == OrganizationId).OrderBy(e => e.Date).ToListAsync();
        var recent = await Db.Registrations.AsNoTracking()
            .Include(r => r.Event).Include(r => r.TicketCategory)
            .Where(r => r.Event.OrganizationId == OrganizationId)
            .OrderByDescending(r => r.CreatedAtUtc).Take(8).ToListAsync();

        var upcoming = events.Where(e => e.EndsAt >= clock.Now).ToList();
        var past = Enumerable.Reverse(events).Where(e => e.EndsAt < clock.Now).ToList();
        // "Active" = visible to the public and not over yet.
        var active = upcoming.Count(e => e.Status == EventStatus.Published && !e.IsTakenDown);

        return View(new DashboardModel(
            events.Count, active, events.Sum(e => e.RegisteredCount), upcoming, past, recent));
    }
}
