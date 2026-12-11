using System.Net;
using EventPlatform.Web.Models.Entities;

namespace EventPlatform.Web.Services;

public class ConfirmationEmail(IEmailSender sender, ILogger<ConfirmationEmail> logger)
{
    /// <summary>Returns false instead of throwing: a mail problem must not undo a saved registration.</summary>
    public async Task<bool> TrySendAsync(Registration registration, Event ev, string ticketName, string confirmationUrl)
    {
        try
        {
            await sender.SendAsync(registration.Email, registration.FullName,
                $"You're registered for {ev.Name}", BuildHtml(registration, ev, ticketName, confirmationUrl));
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Confirmation email failed for registration {Code}", registration.Code);
            return false;
        }
    }

    private static string BuildHtml(Registration registration, Event ev, string ticketName, string url)
    {
        static string H(string text) => WebUtility.HtmlEncode(text);
        return $"""
            <div style="font-family:Arial,sans-serif;max-width:560px;margin:auto;color:#1f2937">
              <h2 style="color:#4f46e5">You're in, {H(registration.FullName)}!</h2>
              <p>Your registration for <strong>{H(ev.Name)}</strong> is confirmed.</p>
              <table cellpadding="6">
                <tr><td>Registration ID</td><td><strong>{registration.Code}</strong></td></tr>
                <tr><td>Ticket</td><td>{H(ticketName)}</td></tr>
                <tr><td>When</td><td>{ev.Date:dddd, d MMMM yyyy}, {ev.StartTime:h:mm tt} to {ev.EndTime:h:mm tt}</td></tr>
                <tr><td>Where</td><td>{H(ev.Venue)}</td></tr>
              </table>
              <p><a href="{H(url)}" style="background:#4f46e5;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none">View your ticket</a></p>
              <p style="color:#6b7280">Questions? Contact {H(ev.OrganizerName)} at {H(ev.ContactEmail)}.</p>
            </div>
            """;
    }
}
