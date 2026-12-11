using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

[Route("events")]
public class EventsController(AppDbContext db, AppClock clock, FileStorage files, SlugService slugs)
    : OrganizerController(db)
{
    private const int ChartDays = 14;

    [HttpGet("new")]
    public async Task<IActionResult> Create()
    {
        var organization = await Db.Organizations.FirstAsync(o => o.Id == OrganizationId);
        return View(new EventForm
        {
            OrganizerName = organization.Name, ContactEmail = organization.Email, ContactPhone = organization.Phone
        });
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(EventForm form)
    {
        if (form.Date < clock.Today) ModelState.AddModelError(nameof(form.Date), "Choose a date that is not in the past.");
        var ev = new Event { OrganizationId = OrganizationId, CreatedAtUtc = clock.UtcNow };
        if (!ModelState.IsValid || !await TrySaveImagesAsync(ev, form)) return View(form);

        form.CopyTo(ev);
        ev.Slug = await slugs.CreateUniqueAsync(ev.Name);
        LandingDefaults.Apply(ev);
        Db.Events.Add(ev);
        await Db.SaveChangesAsync();
        Success("Event created. Next, design its landing page.");
        return RedirectToAction("Index", "LandingPage", new { eventId = ev.Id });
    }

    [HttpGet("{eventId:int}/edit")]
    public async Task<IActionResult> Edit(int eventId) =>
        await FindEventAsync(eventId) is Event ev ? View(EventForm.From(ev)) : NotFound();

    [HttpPost("{eventId:int}/edit")]
    public async Task<IActionResult> Edit(int eventId, EventForm form)
    {
        if (await FindEventAsync(eventId) is not Event ev) return NotFound();
        if (!ModelState.IsValid || !await TrySaveImagesAsync(ev, form)) return View(form);

        form.CopyTo(ev); // the slug stays the same, so links already shared keep working
        await Db.SaveChangesAsync();
        Success("Event details saved.");
        return RedirectToAction(nameof(Edit), new { eventId });
    }

    [HttpGet("{eventId:int}")]
    public async Task<IActionResult> Overview(int eventId)
    {
        var ev = await FindEventAsync(eventId, q => q.Include(e => e.Organization).Include(e => e.TicketCategories));
        if (ev is null) return NotFound();

        var firstDay = clock.Today.AddDays(1 - ChartDays);
        var since = clock.ToUtc(firstDay.ToDateTime(TimeOnly.MinValue));
        var times = await Db.Registrations.Where(r => r.EventId == eventId && r.CreatedAtUtc >= since)
            .Select(r => r.CreatedAtUtc).ToListAsync();
        var counts = times.CountBy(t => DateOnly.FromDateTime(clock.ToLocal(t))).ToDictionary();
        var daily = Enumerable.Range(0, ChartDays).Select(firstDay.AddDays)
            .Select(day => new DailyCount(day, counts.GetValueOrDefault(day))).ToList();

        return View(new EventOverviewModel(ev, RegistrationService.GetClosedReason(ev, clock.Now), daily));
    }

    /// <summary>The landing page exactly as visitors will see it, whether or not it is published.</summary>
    [HttpGet("{eventId:int}/preview")]
    public async Task<IActionResult> Preview(int eventId)
    {
        var ev = await FindEventAsync(eventId, q => q.IncludeLandingPage());
        return ev is null
            ? NotFound()
            : View("~/Views/PublicEvent/Page.cshtml", new EventPageModel { Event = ev, IsPreview = true });
    }

    [HttpPost("{eventId:int}/publish")]
    public Task<IActionResult> Publish(int eventId) => ChangeAsync(eventId, ev =>
    {
        if (ev.Status == EventStatus.Cancelled) return "A cancelled event cannot be published.";
        if (ev.EndsAt <= clock.Now) return "This event's date has passed. Change the date before publishing.";
        if (ev.TicketCategories.Count == 0) return "Add at least one ticket category before publishing.";
        ev.Status = EventStatus.Published;
        Success("Your event is live. Share the public link!");
        return null;
    });

    [HttpPost("{eventId:int}/unpublish")]
    public Task<IActionResult> Unpublish(int eventId) => ChangeAsync(eventId, ev =>
    {
        if (ev.Status != EventStatus.Published) return "Only a published event can be unpublished.";
        ev.Status = EventStatus.Draft;
        Success("The event is hidden from the public again.");
        return null;
    });

    [HttpPost("{eventId:int}/registrations")]
    public Task<IActionResult> SetRegistrations(int eventId, bool closed) => ChangeAsync(eventId, ev =>
    {
        ev.RegistrationsClosed = closed;
        Success(closed ? "Registrations are closed." : "You reopened registrations.");
        return null;
    });

    [HttpPost("{eventId:int}/cancel")]
    public Task<IActionResult> Cancel(int eventId) => ChangeAsync(eventId, ev =>
    {
        if (ev.Status == EventStatus.Draft && ev.RegisteredCount == 0) return "This draft has no participants. Delete it instead.";
        ev.Status = EventStatus.Cancelled;
        Success("The event is cancelled. Its public page now says so.");
        return null;
    });

    [HttpPost("{eventId:int}/delete")]
    public async Task<IActionResult> Delete(int eventId)
    {
        var ev = await FindEventAsync(eventId, q => q.Include(e => e.LandingPage)
            .Include(e => e.Sections).ThenInclude(s => s.Items));
        if (ev is null) return NotFound();
        if (await Db.Registrations.AnyAsync(r => r.EventId == eventId))
        {
            Error("People have registered for this event, so it cannot be deleted. Cancel it instead.");
            return RedirectToAction(nameof(Overview), new { eventId });
        }

        List<string?> images = [ev.BannerPath, ev.LogoPath, ev.LandingPage.BannerPath,
            .. ev.Sections.Select(s => s.ImagePath), .. ev.Sections.SelectMany(s => s.Items).Select(i => i.ImagePath)];
        Db.Events.Remove(ev);
        await Db.SaveChangesAsync();
        images.ForEach(files.DeleteImage);
        Success($"\"{ev.Name}\" was deleted.");
        return RedirectToAction("Index", "Dashboard");
    }

    /// <summary>Loads the event, applies a change that may be refused with a message, and saves.</summary>
    private async Task<IActionResult> ChangeAsync(int eventId, Func<Event, string?> change)
    {
        var ev = await FindEventAsync(eventId, q => q.Include(e => e.TicketCategories));
        if (ev is null) return NotFound();
        if (change(ev) is string error) Error(error);
        else await Db.SaveChangesAsync();
        return RedirectToAction(nameof(Overview), new { eventId });
    }

    private async Task<bool> TrySaveImagesAsync(Event ev, EventForm form)
    {
        try
        {
            ev.BannerPath = await files.ReplaceImageAsync(ev.BannerPath, form.BannerFile);
            ev.LogoPath = await files.ReplaceImageAsync(ev.LogoPath, form.LogoFile);
            return true;
        }
        catch (UploadException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return false;
        }
    }
}
