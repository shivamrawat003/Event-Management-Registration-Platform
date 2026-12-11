using EventPlatform.Web.Data;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Controllers;

/// <summary>Step 3: the registration form builder.</summary>
[Route("events/{eventId:int}/form")]
public class FormBuilderController(AppDbContext db) : OrganizerController(db)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId) =>
        await FindFormAsync(eventId) is Event ev ? View(ev) : NotFound();

    [HttpPost("")]
    public async Task<IActionResult> Add(int eventId, FieldForm form)
    {
        if (await FindFormAsync(eventId) is not Event ev) return NotFound();
        if (ShowInvalid()) return Back(eventId);

        var field = new FormField { Type = form.Type, SortOrder = ev.FormFields.NextSortOrder() };
        form.CopyTo(field);
        ev.FormFields.Add(field);
        await Db.SaveChangesAsync();
        Success($"Added \"{field.Label}\".");
        return Back(eventId);
    }

    [HttpPost("preset")]
    public async Task<IActionResult> AddPreset(int eventId, string name)
    {
        if (await FindFormAsync(eventId) is not Event ev) return NotFound();
        if (FormPresets.Create(name) is not FormField field) return BadRequest();
        if (field.SystemField != SystemField.None && ev.FormFields.Any(f => f.SystemField == field.SystemField))
        {
            Error($"The form already has \"{name}\".");
            return Back(eventId);
        }

        field.SortOrder = ev.FormFields.NextSortOrder();
        ev.FormFields.Add(field);
        await Db.SaveChangesAsync();
        Success($"Added \"{name}\".");
        return Back(eventId);
    }

    [HttpPost("{fieldId:int}")]
    public async Task<IActionResult> Update(int eventId, int fieldId, FieldForm form)
    {
        if (await FindFieldAsync(eventId, fieldId) is not FormField field) return NotFound();
        if (ShowInvalid()) return Back(eventId);

        // The type is fixed once created, so answers already collected stay meaningful.
        form.CopyTo(field);
        if (IsLocked(field)) field.IsRequired = true;
        await Db.SaveChangesAsync();
        Success("Field saved.");
        return Back(eventId);
    }

    [HttpPost("{fieldId:int}/delete")]
    public async Task<IActionResult> Delete(int eventId, int fieldId)
    {
        if (await FindFieldAsync(eventId, fieldId) is not FormField field) return NotFound();
        if (IsLocked(field))
        {
            Error("Name and email are needed for every registration and cannot be removed.");
            return Back(eventId);
        }

        // Keep the field (hidden) when people already answered it, so their answers are not lost.
        if (await Db.RegistrationAnswers.AnyAsync(a => a.FormFieldId == fieldId)) field.IsArchived = true;
        else Db.FormFields.Remove(field);
        await Db.SaveChangesAsync();
        Success($"Removed \"{field.Label}\".");
        return Back(eventId);
    }

    [HttpPost("{fieldId:int}/move")]
    public async Task<IActionResult> Move(int eventId, int fieldId, bool up)
    {
        if (await FindFormAsync(eventId) is not Event ev) return NotFound();
        ev.FormFields.Move(fieldId, up);
        await Db.SaveChangesAsync();
        return Back(eventId);
    }

    /// <summary>Called by drag-and-drop with the field ids in their new order.</summary>
    [HttpPost("order")]
    public async Task<IActionResult> Order(int eventId, [FromBody] List<int> ids)
    {
        if (await FindFormAsync(eventId) is not Event ev) return NotFound();
        ev.FormFields.Arrange(ids);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Name and email cannot be removed or made optional: the confirmation needs them.</summary>
    public static bool IsLocked(FormField field) =>
        field.SystemField is SystemField.FullName or SystemField.Email;

    private Task<Event?> FindFormAsync(int eventId) => FindEventAsync(eventId, q => q
        .Include(e => e.FormFields.Where(f => !f.IsArchived).OrderBy(f => f.SortOrder))
        .ThenInclude(f => f.Options.OrderBy(o => o.SortOrder)));

    private async Task<FormField?> FindFieldAsync(int eventId, int fieldId) =>
        (await FindFormAsync(eventId))?.FormFields.FirstOrDefault(f => f.Id == fieldId);

    private RedirectToActionResult Back(int eventId) => RedirectToAction(nameof(Index), new { eventId });
}
