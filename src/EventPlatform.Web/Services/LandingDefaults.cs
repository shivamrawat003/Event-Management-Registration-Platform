using System.Text.RegularExpressions;
using EventPlatform.Web.Models.Entities;

namespace EventPlatform.Web.Services;

/// <summary>Starting content for a new event, and the fixed choices offered by the page builder.</summary>
public static partial class LandingDefaults
{
    /// <summary>Font name as shown to the organizer, and the CSS it turns into.</summary>
    public static readonly Dictionary<string, string> Fonts = new()
    {
        ["Inter"] = "'Inter', system-ui, sans-serif",
        ["Poppins"] = "'Poppins', system-ui, sans-serif",
        ["Lora"] = "'Lora', Georgia, serif",
        ["Playfair Display"] = "'Playfair Display', Georgia, serif",
        ["Space Grotesk"] = "'Space Grotesk', system-ui, sans-serif"
    };

    public static readonly string[] Categories =
        ["Technology", "Conference", "Workshop", "College fest", "Cultural", "Sports", "Business", "Community", "Other"];

    public static string DisplayName(this SectionType type) => type switch
    {
        SectionType.About => "About the Event",
        SectionType.Schedule => "Event Schedule",
        SectionType.Speakers => "Speakers / Guests",
        SectionType.Venue => "Venue Details",
        SectionType.Faq => "FAQs",
        SectionType.Contact => "Contact Information",
        SectionType.Gallery => "Photo Gallery",
        SectionType.Text => "Text & Image",
        _ => type.ToString()
    };

    /// <summary>List-style sections hold items such as speakers or FAQs.</summary>
    public static bool HasItems(this SectionType type) =>
        type is SectionType.Schedule or SectionType.Speakers or SectionType.Sponsors or SectionType.Faq or SectionType.Gallery;

    public static string DisplayName(this FieldType type) => type switch
    {
        FieldType.ShortText => "Short text",
        FieldType.LongText => "Long text",
        FieldType.File => "File upload",
        _ => type.ToString()
    };

    public static bool HasOptions(this FieldType type) =>
        type is FieldType.Dropdown or FieldType.Radio or FieldType.Checkbox;

    /// <summary>Gives a new event a page and a form that already work, so organizers edit instead of starting blank.</summary>
    public static void Apply(Event ev)
    {
        ev.LandingPage = new LandingPage { Headline = ev.Name };
        ev.Sections =
        [
            Section(SectionType.About, 1), Section(SectionType.Venue, 2), Section(SectionType.Contact, 3)
        ];
        ev.FormFields =
        [
            new() { Label = "Full name", Type = FieldType.ShortText, SystemField = SystemField.FullName, IsRequired = true, SortOrder = 1 },
            new() { Label = "Email", Type = FieldType.Email, SystemField = SystemField.Email, IsRequired = true, SortOrder = 2 },
            new() { Label = "Phone", Type = FieldType.Phone, SystemField = SystemField.Phone, IsRequired = true, SortOrder = 3 }
        ];
        ev.TicketCategories = [new() { Name = "General", Quantity = 100, SortOrder = 1 }];
    }

    public static LandingSection Section(SectionType type, int order) =>
        new() { Type = type, Title = type.DisplayName(), SortOrder = order };

    /// <summary>Turns a YouTube or Vimeo link into its embed URL. Null for anything else.</summary>
    public static string? VideoEmbedUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var youTube = YouTubePattern().Match(url);
        if (youTube.Success) return $"https://www.youtube-nocookie.com/embed/{youTube.Groups[1].Value}";
        var vimeo = VimeoPattern().Match(url);
        return vimeo.Success ? $"https://player.vimeo.com/video/{vimeo.Groups[1].Value}" : null;
    }

    [GeneratedRegex(@"^https?://(?:www\.|m\.)?(?:youtube\.com/(?:watch\?(?:.*&)?v=|shorts/|embed/)|youtu\.be/)([\w-]{11})")]
    private static partial Regex YouTubePattern();

    [GeneratedRegex(@"^https?://(?:www\.)?vimeo\.com/(\d+)")]
    private static partial Regex VimeoPattern();
}

public static class LandingTheme
{
    /// <summary>The page's colors and font as CSS variables. All values were validated when saved.</summary>
    public static string ToCss(LandingPage page)
    {
        var radius = page.ButtonStyle switch { ButtonStyle.Pill => "999px", ButtonStyle.Square => "0", _ => "8px" };
        return $"--primary:{page.PrimaryColor};--on-primary:{ReadableOn(page.PrimaryColor)};--bg:{page.BackgroundColor};" +
               $"--text:{page.TextColor};--font:{LandingDefaults.Fonts.GetValueOrDefault(page.Font, "sans-serif")};--radius:{radius}";
    }

    /// <summary>Black or white, whichever is easier to read on the given background.</summary>
    public static string ReadableOn(string hexColor)
    {
        var rgb = Convert.ToInt32(hexColor[1..], 16);
        var (r, g, b) = (rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);
        return r * 0.299 + g * 0.587 + b * 0.114 > 150 ? "#000000" : "#ffffff";
    }
}
