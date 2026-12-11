using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

[Route("events/{eventId:int}/participants")]
public class ParticipantsController(AppDbContext db, AppClock clock, FileStorage files) : OrganizerController(db)
{
    private const int PageSize = 25;

    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId, ParticipantFilter filter)
    {
        var ev = await FindEventAsync(eventId, q => q.Include(e => e.TicketCategories));
        if (ev is null) return NotFound();

        var query = Filter(eventId, filter);
        var total = await query.CountAsync();
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        filter.Page = Math.Clamp(filter.Page, 1, pageCount);
        var items = await query.Include(r => r.TicketCategory)
            .Skip((filter.Page - 1) * PageSize).Take(PageSize).ToListAsync();
        return View(new ParticipantsModel(ev, filter, items, total, pageCount));
    }

    [HttpGet("{registrationId:int}")]
    public async Task<IActionResult> Details(int eventId, int registrationId)
    {
        if (await FindEventAsync(eventId) is null) return NotFound();
        var registration = await Db.Registrations.AsNoTracking()
            .Include(r => r.TicketCategory).Include(r => r.Answers)
            .FirstOrDefaultAsync(r => r.Id == registrationId && r.EventId == eventId);
        return registration is null ? NotFound() : View(registration);
    }

    /// <summary>Exports everyone who matches the current filters, not just the visible page.</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export(int eventId, ParticipantFilter filter)
    {
        if (await FindEventAsync(eventId, q => q.Include(e => e.FormFields)) is not Event ev) return NotFound();

        var registrations = await Filter(eventId, filter)
            .Include(r => r.TicketCategory).Include(r => r.Answers).AsSplitQuery().ToListAsync();
        // Archived fields stay in the export only while somebody's answer needs them.
        var answered = registrations.SelectMany(r => r.Answers).Select(a => a.FormFieldId).ToHashSet();
        var fields = ev.FormFields
            .Where(f => f.SystemField == SystemField.None && (!f.IsArchived || answered.Contains(f.Id)))
            .OrderBy(f => f.SortOrder).ToList();

        List<IEnumerable<string?>> rows =
        [
            ["Registration ID", "Full name", "Email", "Phone", "Ticket", "Registered at", .. fields.Select(f => f.Label)]
        ];
        foreach (var r in registrations)
        {
            var answers = r.Answers.ToDictionary(a => a.FormFieldId, a => a.Value);
            rows.Add([r.Code, r.FullName, r.Email, r.Phone, r.TicketCategory.Name,
                clock.ToLocal(r.CreatedAtUtc).ToString("yyyy-MM-dd HH:mm"),
                .. fields.Select(f => answers.GetValueOrDefault(f.Id))]);
        }
        return File(CsvWriter.Write(rows), "text/csv", $"{ev.Slug}-participants.csv");
    }

    /// <summary>Downloads a file a participant uploaded.</summary>
    [HttpGet("files/{answerId:int}")]
    public async Task<IActionResult> Download(int eventId, int answerId)
    {
        if (await FindEventAsync(eventId) is null) return NotFound();
        var answer = await Db.RegistrationAnswers.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == answerId && a.Registration.EventId == eventId && a.StoredFileName != null);
        if (answer is null) return NotFound();
        var path = files.GetDocumentPath(answer.StoredFileName!);
        return System.IO.File.Exists(path) ? PhysicalFile(path, "application/octet-stream", answer.Value) : NotFound();
    }

    private IQueryable<Registration> Filter(int eventId, ParticipantFilter filter)
    {
        var query = Db.Registrations.AsNoTracking().Where(r => r.EventId == eventId);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = filter.Search.Trim();
            query = query.Where(r => r.FullName.Contains(text) || r.Email.Contains(text)
                                     || (r.Phone != null && r.Phone.Contains(text)));
        }
        if (filter.TicketId is int ticketId) query = query.Where(r => r.TicketCategoryId == ticketId);
        if (filter.From is DateOnly from)
        {
            var start = clock.ToUtc(from.ToDateTime(TimeOnly.MinValue));
            query = query.Where(r => r.CreatedAtUtc >= start);
        }
        if (filter.To is DateOnly to && to < DateOnly.MaxValue)
        {
            var end = clock.ToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue)); // the "to" day is included
            query = query.Where(r => r.CreatedAtUtc < end);
        }
        return query.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id);
    }
}
