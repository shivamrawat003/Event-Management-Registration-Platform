using EventPlatform.Web.Data;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

/// <summary>Step 4: ticket categories, the overall limit and the registration window.</summary>
[Route("events/{eventId:int}/tickets")]
public class TicketsController(AppDbContext db) : OrganizerController(db)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId) =>
        await FindTicketsAsync(eventId) is Event ev ? View(ev) : NotFound();

    [HttpPost("settings")]
    public async Task<IActionResult> SaveSettings(int eventId, CapacityForm form)
    {
        if (await FindTicketsAsync(eventId) is not Event ev) return NotFound();
        if (ShowInvalid()) return Back(eventId);
        if (form.MaxRegistrations < ev.RegisteredCount)
            return Refuse(eventId, $"{ev.RegisteredCount} people have already registered, so the limit cannot be lower than that.");
        if (form.RegistrationClosesAt > ev.EndsAt)
            return Refuse(eventId, "Registrations must close before the event ends.");

        ev.MaxRegistrations = form.MaxRegistrations;
        ev.RegistrationOpensAt = form.RegistrationOpensAt;
        ev.RegistrationClosesAt = form.RegistrationClosesAt;
        return await SaveAsync(eventId, "Registration settings saved.");
    }

    [HttpPost("")]
    public Task<IActionResult> Add(int eventId, TicketForm form) => SaveTicketAsync(eventId, null, form);

    [HttpPost("{ticketId:int}")]
    public Task<IActionResult> Update(int eventId, int ticketId, TicketForm form) => SaveTicketAsync(eventId, ticketId, form);

    [HttpPost("{ticketId:int}/delete")]
    public async Task<IActionResult> Delete(int eventId, int ticketId)
    {
        var ev = await FindTicketsAsync(eventId);
        if (ev?.TicketCategories.FirstOrDefault(t => t.Id == ticketId) is not TicketCategory ticket) return NotFound();
        if (ticket.RegisteredCount > 0)
            return Refuse(eventId, "People hold this ticket, so it cannot be removed. Lower its quantity to stop new registrations.");
        if (ev.TicketCategories.Count == 1)
            return Refuse(eventId, "An event needs at least one ticket category.");

        Db.TicketCategories.Remove(ticket);
        return await SaveAsync(eventId, $"Removed \"{ticket.Name}\".");
    }

    private async Task<IActionResult> SaveTicketAsync(int eventId, int? ticketId, TicketForm form)
    {
        if (await FindTicketsAsync(eventId) is not Event ev) return NotFound();
        if (ShowInvalid()) return Back(eventId);

        var ticket = ticketId is null
            ? new TicketCategory { SortOrder = ev.TicketCategories.Count + 1 }
            : ev.TicketCategories.FirstOrDefault(t => t.Id == ticketId);
        if (ticket is null) return NotFound();

        var name = form.Name.Trim();
        if (ev.TicketCategories.Any(t => t != ticket && t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return Refuse(eventId, $"There is already a \"{name}\" category.");
        if (form.Quantity < ticket.RegisteredCount)
            return Refuse(eventId, $"{ticket.RegisteredCount} people already hold this ticket, so the quantity cannot be lower than that.");

        ticket.Name = name;
        ticket.Description = form.Description?.Trim();
        ticket.Quantity = form.Quantity;
        if (ticketId is null) ev.TicketCategories.Add(ticket);
        return await SaveAsync(eventId, "Ticket category saved.");
    }

    private async Task<IActionResult> SaveAsync(int eventId, string message)
    {
        try
        {
            await Db.SaveChangesAsync();
            Success(message);
        }
        catch (DbUpdateException)
        {
            // Someone registered between our check and the save, and a database constraint stepped in.
            Error("Seat numbers changed while you were editing. Please try again.");
        }
        return Back(eventId);
    }

    private Task<Event?> FindTicketsAsync(int eventId) =>
        FindEventAsync(eventId, q => q.Include(e => e.TicketCategories.OrderBy(t => t.SortOrder)));

    private RedirectToActionResult Refuse(int eventId, string message)
    {
        Error(message);
        return Back(eventId);
    }

    private RedirectToActionResult Back(int eventId) => RedirectToAction(nameof(Index), new { eventId });
}
