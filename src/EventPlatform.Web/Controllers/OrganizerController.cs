using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

/// <summary>
/// Base class for everything an organization does after signing in. Every event is loaded through
/// FindEventAsync, which is what keeps organizations out of each other's data.
/// </summary>
[Authorize(Roles = Roles.Organization)]
public abstract class OrganizerController(AppDbContext db) : Controller
{
    protected AppDbContext Db { get; } = db;

    protected int OrganizationId => User.GetId();

    /// <summary>Returns null (so the action answers 404) when the event belongs to someone else.</summary>
    protected async Task<Event?> FindEventAsync(int eventId, Func<IQueryable<Event>, IQueryable<Event>>? include = null)
    {
        IQueryable<Event> query = Db.Events;
        if (include is not null) query = include(query);
        var ev = await query.AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == eventId && e.OrganizationId == OrganizationId);
        ViewData["Event"] = ev; // used by _EventLayout for the header and the step tabs
        return ev;
    }

    protected void Success(string message) => TempData["Success"] = message;

    protected void Error(string message) => TempData["Error"] = message;

    /// <summary>Small builder forms show their first validation problem as a message after redirecting.</summary>
    protected bool ShowInvalid()
    {
        if (ModelState.IsValid) return false;
        var error = ModelState.Values.SelectMany(v => v.Errors).First();
        Error(string.IsNullOrEmpty(error.ErrorMessage) ? "Please check the form and try again." : error.ErrorMessage);
        return true;
    }
}
