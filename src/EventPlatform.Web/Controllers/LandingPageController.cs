using EventPlatform.Web.Data;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Models.ViewModels;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Web.Controllers;

/// <summary>Step 2: the landing page builder.</summary>
[Route("events/{eventId:int}/page")]
public class LandingPageController(AppDbContext db, FileStorage files) : OrganizerController(db)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int eventId) =>
        await FindPageAsync(eventId) is Event ev ? View(ev) : NotFound();

    [HttpPost("")]
    public async Task<IActionResult> Save(int eventId, LandingPageForm form)
    {
        if (await FindPageAsync(eventId) is not Event ev) return NotFound();
        if (ShowInvalid()) return Back(eventId);

        form.CopyTo(ev.LandingPage);
        return await SaveWithImageAsync(eventId, null, async () =>
        {
            if (form.RemoveBanner)
            {
                files.DeleteImage(ev.LandingPage.BannerPath);
                ev.LandingPage.BannerPath = null;
            }
            ev.LandingPage.BannerPath = await files.ReplaceImageAsync(ev.LandingPage.BannerPath, form.BannerFile);
        });
    }

    [HttpPost("sections")]
    public async Task<IActionResult> AddSection(int eventId, SectionType type)
    {
        if (await FindPageAsync(eventId) is not Event ev) return NotFound();
        if (ShowInvalid()) return Back(eventId);

        var section = LandingDefaults.Section(type, ev.Sections.NextSortOrder());
        ev.Sections.Add(section);
        await Db.SaveChangesAsync();
        return Back(eventId, section.Id);
    }

    [HttpPost("sections/{sectionId:int}")]
    public async Task<IActionResult> SaveSection(int eventId, int sectionId, SectionForm form)
    {
        if (await FindSectionAsync(eventId, sectionId) is not LandingSection section) return NotFound();
        if (ShowInvalid()) return Back(eventId, sectionId);

        section.Title = form.Title.Trim();
        section.Body = form.Body?.Trim();
        return await SaveWithImageAsync(eventId, sectionId, async () =>
        {
            if (form.RemoveImage)
            {
                files.DeleteImage(section.ImagePath);
                section.ImagePath = null;
            }
            section.ImagePath = await files.ReplaceImageAsync(section.ImagePath, form.ImageFile);
        });
    }

    [HttpPost("sections/{sectionId:int}/delete")]
    public async Task<IActionResult> DeleteSection(int eventId, int sectionId)
    {
        if (await FindSectionAsync(eventId, sectionId) is not LandingSection section) return NotFound();
        List<string?> images = [section.ImagePath, .. section.Items.Select(i => i.ImagePath)];
        Db.LandingSections.Remove(section);
        await Db.SaveChangesAsync();
        images.ForEach(files.DeleteImage);
        return Back(eventId);
    }

    [HttpPost("sections/{sectionId:int}/move")]
    public async Task<IActionResult> MoveSection(int eventId, int sectionId, bool up)
    {
        if (await FindPageAsync(eventId) is not Event ev) return NotFound();
        ev.Sections.Move(sectionId, up);
        await Db.SaveChangesAsync();
        return Back(eventId);
    }

    /// <summary>Called by drag-and-drop with the section ids in their new order.</summary>
    [HttpPost("sections/order")]
    public async Task<IActionResult> OrderSections(int eventId, [FromBody] List<int> ids)
    {
        if (await FindPageAsync(eventId) is not Event ev) return NotFound();
        ev.Sections.Arrange(ids);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("sections/{sectionId:int}/items")]
    public async Task<IActionResult> SaveItem(int eventId, int sectionId, SectionItemForm form)
    {
        if (await FindSectionAsync(eventId, sectionId) is not LandingSection section) return NotFound();
        if (ShowInvalid()) return Back(eventId, sectionId);

        var isPhoto = section.Type == SectionType.Gallery;
        if (!isPhoto && string.IsNullOrWhiteSpace(form.Title))
        {
            Error("The first field is required.");
            return Back(eventId, sectionId);
        }
        if (isPhoto && form.ItemId is null && form.ImageFile is null)
        {
            Error("Choose a photo to upload.");
            return Back(eventId, sectionId);
        }

        var item = form.ItemId is int id
            ? section.Items.FirstOrDefault(i => i.Id == id)
            : new SectionItem { SortOrder = section.Items.NextSortOrder() };
        if (item is null) return NotFound();

        item.Title = form.Title?.Trim() ?? "";
        item.Subtitle = form.Subtitle?.Trim();
        item.Body = form.Body?.Trim();
        return await SaveWithImageAsync(eventId, sectionId, async () =>
        {
            item.ImagePath = await files.ReplaceImageAsync(item.ImagePath, form.ImageFile);
            if (form.ItemId is null) section.Items.Add(item);
        });
    }

    [HttpPost("sections/{sectionId:int}/items/{itemId:int}/delete")]
    public async Task<IActionResult> DeleteItem(int eventId, int sectionId, int itemId)
    {
        var section = await FindSectionAsync(eventId, sectionId);
        if (section?.Items.FirstOrDefault(i => i.Id == itemId) is not SectionItem item) return NotFound();
        Db.SectionItems.Remove(item);
        await Db.SaveChangesAsync();
        files.DeleteImage(item.ImagePath);
        return Back(eventId, sectionId);
    }

    [HttpPost("sections/{sectionId:int}/items/{itemId:int}/move")]
    public async Task<IActionResult> MoveItem(int eventId, int sectionId, int itemId, bool up)
    {
        if (await FindSectionAsync(eventId, sectionId) is not LandingSection section) return NotFound();
        section.Items.Move(itemId, up);
        await Db.SaveChangesAsync();
        return Back(eventId, sectionId);
    }

    private Task<Event?> FindPageAsync(int eventId) => FindEventAsync(eventId, q => q.IncludeLandingPage());

    private async Task<LandingSection?> FindSectionAsync(int eventId, int sectionId) =>
        (await FindPageAsync(eventId))?.Sections.FirstOrDefault(s => s.Id == sectionId);

    /// <summary>Runs an image change and saves; a refused upload is reported and nothing is saved.</summary>
    private async Task<IActionResult> SaveWithImageAsync(int eventId, int? sectionId, Func<Task> changeImage)
    {
        try
        {
            await changeImage();
            await Db.SaveChangesAsync();
            Success("Saved.");
        }
        catch (UploadException ex)
        {
            Error(ex.Message);
        }
        return Back(eventId, sectionId);
    }

    /// <summary>Returns to the builder with the section that was being edited still open.</summary>
    private RedirectToActionResult Back(int eventId, int? section = null) =>
        RedirectToAction(nameof(Index), new { eventId, section });
}
