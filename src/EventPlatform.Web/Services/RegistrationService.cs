using System.Security.Cryptography;
using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Services;

public record RegistrationResult(Registration? Registration, string? Error);

public class RegistrationService(AppDbContext db, AppClock clock, FileStorage files)
{
    // No 0/O or 1/I, so a code can be read out loud.
    private const string CodeAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>
    /// Why visitors cannot register right now, or null when registration is open.
    /// Needs Organization and TicketCategories to be loaded.
    /// </summary>
    public static string? GetClosedReason(Event ev, DateTime now)
    {
        if (ev.Status == EventStatus.Cancelled) return "This event has been cancelled.";
        if (ev.Status != EventStatus.Published || ev.IsTakenDown || !ev.Organization.IsActive)
            return "This event is not open to the public.";
        if (ev.RegistrationsClosed) return "The organizer has closed registrations.";
        if (now >= ev.EffectiveClosesAt) return "Registrations have ended.";
        if (now < ev.RegistrationOpensAt) return $"Registrations open on {ev.RegistrationOpensAt:d MMM yyyy, h:mm tt}.";
        if (ev.SeatsRemaining <= 0) return "All seats are taken.";
        return null;
    }

    /// <summary>Takes a seat and saves the registration, or explains why it could not.</summary>
    public async Task<RegistrationResult> RegisterAsync(Event ev, int ticketCategoryId, FormSubmission submission)
    {
        if (GetClosedReason(ev, clock.Now) is string closed) return new(null, closed);
        if (ev.TicketCategories.All(t => t.Id != ticketCategoryId)) return new(null, "Choose a ticket category.");

        var fields = ev.FormFields.Where(f => !f.IsArchived).ToList();
        var email = SystemValue(fields, submission, SystemField.Email)!;
        if (await IsRegisteredAsync(ev.Id, email)) return AlreadyRegistered();

        var registration = new Registration
        {
            Code = "REG-" + RandomNumberGenerator.GetString(CodeAlphabet, 10),
            EventId = ev.Id,
            TicketCategoryId = ticketCategoryId,
            FullName = SystemValue(fields, submission, SystemField.FullName)!,
            Email = email,
            Phone = SystemValue(fields, submission, SystemField.Phone),
            CreatedAtUtc = clock.UtcNow
        };

        var storedFiles = new List<string>();
        var saved = false;
        try
        {
            await AddAnswersAsync(registration, fields, submission, storedFiles);

            await using var transaction = await db.Database.BeginTransactionAsync();
            if (!await TakeSeatAsync(ev.Id, ticketCategoryId))
                return new(null, "Sorry, the last seat in this category was just taken.");
            db.Registrations.Add(registration);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            saved = true;
            return new(registration, null);
        }
        catch (DbUpdateException)
        {
            // Two requests with one email can both pass the check above; the unique index stops the second.
            db.ChangeTracker.Clear();
            if (await IsRegisteredAsync(ev.Id, email)) return AlreadyRegistered();
            throw;
        }
        finally
        {
            if (!saved) storedFiles.ForEach(files.DeleteDocument);
        }
    }

    /// <summary>
    /// Each UPDATE checks and increments in one statement, so two visitors can never get the same last seat.
    /// The caller's transaction rolls both back if anything fails later.
    /// </summary>
    private async Task<bool> TakeSeatAsync(int eventId, int ticketCategoryId)
    {
        var eventRows = await db.Events
            .Where(e => e.Id == eventId && e.Status == EventStatus.Published
                        && !e.RegistrationsClosed && !e.IsTakenDown
                        && (e.MaxRegistrations == null || e.RegisteredCount < e.MaxRegistrations))
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.RegisteredCount, e => e.RegisteredCount + 1));
        if (eventRows == 0) return false;

        var ticketRows = await db.TicketCategories
            .Where(t => t.Id == ticketCategoryId && t.EventId == eventId && t.RegisteredCount < t.Quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RegisteredCount, t => t.RegisteredCount + 1));
        return ticketRows == 1;
    }

    private async Task AddAnswersAsync(Registration registration, List<FormField> fields,
        FormSubmission submission, List<string> storedFiles)
    {
        foreach (var field in fields)
        {
            var answer = new RegistrationAnswer { FormFieldId = field.Id, FieldLabel = field.Label };
            if (submission.Files.TryGetValue(field.Id, out var file))
            {
                answer.StoredFileName = await files.SaveDocumentAsync(file);
                storedFiles.Add(answer.StoredFileName);
                var name = Path.GetFileName(file.FileName);
                answer.Value = name.Length > 200 ? name[^200..] : name;
            }
            else
            {
                answer.Value = submission.ValueOf(field);
            }
            registration.Answers.Add(answer);
        }
    }

    private static string? SystemValue(List<FormField> fields, FormSubmission submission, SystemField which) =>
        fields.FirstOrDefault(f => f.SystemField == which) is FormField field ? submission.ValueOf(field) : null;

    private Task<bool> IsRegisteredAsync(int eventId, string email) =>
        db.Registrations.AnyAsync(r => r.EventId == eventId && r.Email == email);

    private static RegistrationResult AlreadyRegistered() =>
        new(null, "This email address is already registered for the event.");
}
