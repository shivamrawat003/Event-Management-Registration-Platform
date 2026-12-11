using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using EventPlatform.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Services;

public partial class SlugService(AppDbContext db)
{
    /// <summary>"TechFest 2027!" becomes "techfest-2027", then "techfest-2027-2" if that is taken.</summary>
    public async Task<string> CreateUniqueAsync(string name)
    {
        var slug = Slugify(name);
        var candidate = slug;
        for (var n = 2; await db.Events.AnyAsync(e => e.Slug == candidate); n++)
            candidate = $"{slug}-{n}";
        return candidate;
    }

    public static string Slugify(string name)
    {
        // Split accented letters into letter + accent, then drop the accent: "Café" -> "cafe".
        var plain = string.Concat(name.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
        var slug = NotLetterOrDigit().Replace(plain.ToLowerInvariant(), "-").Trim('-');
        if (slug.Length > 80) slug = slug[..80].Trim('-');
        return slug.Length == 0 ? "event" : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotLetterOrDigit();
}
