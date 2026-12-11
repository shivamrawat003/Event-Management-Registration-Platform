using EventPlatform.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Data;

public static class EventQueries
{
    /// <summary>Everything the landing page shows. Split into several SQL queries to avoid a huge join.</summary>
    public static IQueryable<Event> IncludeLandingPage(this IQueryable<Event> events) => events
        .Include(e => e.Organization)
        .Include(e => e.LandingPage)
        .Include(e => e.Sections.OrderBy(s => s.SortOrder)).ThenInclude(s => s.Items.OrderBy(i => i.SortOrder))
        .Include(e => e.FormFields.Where(f => !f.IsArchived).OrderBy(f => f.SortOrder))
            .ThenInclude(f => f.Options.OrderBy(o => o.SortOrder))
        .Include(e => e.TicketCategories.OrderBy(t => t.SortOrder))
        .AsSplitQuery();
}
