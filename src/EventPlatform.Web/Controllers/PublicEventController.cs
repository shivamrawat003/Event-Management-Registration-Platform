using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

/// <summary>Everything visitors can do without an account.</summary>
public class PublicEventController(
    AppDbContext db, AppClock clock, RegistrationService registrations, ConfirmationEmail confirmationEmail) : Controller
{
    [HttpGet("/event/{slug}")]
    public async Task<IActionResult> Page(string slug) =>
        await FindPublicEventAsync(slug) is Event ev
            ? View(new EventPageModel { Event = ev, ClosedReason = RegistrationService.GetClosedReason(ev, clock.Now) })
            : NotFound();

    [HttpPost("/event/{slug}"), EnableRateLimiting(RateLimits.Registration)]
    public async Task<IActionResult> Register(string slug, [FromForm] int? ticketCategoryId)
    {
        if (await FindPublicEventAsync(slug) is not Event ev) return NotFound();

        var submission = RegistrationFormReader.Read(ev.FormFields, Request.Form);
        var error = !submission.IsValid ? "Please correct the highlighted fields."
            : ticketCategoryId is null ? "Choose a ticket category."
            : null;

        if (error is null)
        {
            var result = await registrations.RegisterAsync(ev, ticketCategoryId!.Value, submission);
            if (result.Registration is Registration registration)
            {
                await SendConfirmationAsync(registration, ev);
                return RedirectToAction(nameof(Confirmation), new { code = registration.Code });
            }
            error = result.Error;
        }

        // Reload so the page shows up-to-date seat numbers next to what the visitor typed.
        if (await FindPublicEventAsync(slug) is not Event latest) return NotFound();
        return View(nameof(Page), new EventPageModel
        {
            Event = latest, ClosedReason = RegistrationService.GetClosedReason(latest, clock.Now),
            Submission = submission, TicketCategoryId = ticketCategoryId, FormError = error
        });
    }

    [HttpGet("/registration/{code}")]
    public async Task<IActionResult> Confirmation(string code) =>
        await FindRegistrationAsync(code) is Registration r ? View(r) : NotFound();

    [HttpGet("/registration/{code}/qr.png")]
    public async Task<IActionResult> TicketQr(string code, bool download = false)
    {
        if (await FindRegistrationAsync(code) is not Registration r) return NotFound();
        var png = QrCode.CreatePng(ConfirmationUrl(r.Code));
        return download ? File(png, "image/png", $"{r.Code}.png") : File(png, "image/png");
    }

    private async Task SendConfirmationAsync(Registration registration, Event ev)
    {
        var ticketName = ev.TicketCategories.First(t => t.Id == registration.TicketCategoryId).Name;
        if (!await confirmationEmail.TrySendAsync(registration, ev, ticketName, ConfirmationUrl(registration.Code))) return;
        await db.Registrations.Where(r => r.Id == registration.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ConfirmationEmailSent, true));
    }

    private string ConfirmationUrl(string code) =>
        Url.Action(nameof(Confirmation), "PublicEvent", new { code }, Request.Scheme)!;

    private Task<Registration?> FindRegistrationAsync(string code) => db.Registrations.AsNoTracking()
        .Include(r => r.Event).Include(r => r.TicketCategory).FirstOrDefaultAsync(r => r.Code == code);

    /// <summary>Drafts, taken-down events and events of deactivated organizations do not exist for the public.</summary>
    private Task<Event?> FindPublicEventAsync(string slug) => db.Events.AsNoTracking().IncludeLandingPage()
        .FirstOrDefaultAsync(e => e.Slug == slug && e.Status != EventStatus.Draft && !e.IsTakenDown && e.Organization.IsActive);
}
