using System.ComponentModel.DataAnnotations;

namespace EventPlatform.Web.Models.Entities;

/// <summary>Page-level content and theme. One row per event (shares the event's key).</summary>
public class LandingPage
{
    [Key] public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public LandingTemplate Template { get; set; }
    [MaxLength(150)] public string Headline { get; set; } = "";
    [MaxLength(250)] public string? Tagline { get; set; }
    /// <summary>One highlight per line.</summary>
    [MaxLength(1000)] public string? Highlights { get; set; }
    /// <summary>Overrides the event banner on the landing page when set.</summary>
    [MaxLength(200)] public string? BannerPath { get; set; }
    [MaxLength(7)] public string PrimaryColor { get; set; } = "#4f46e5";
    [MaxLength(7)] public string BackgroundColor { get; set; } = "#ffffff";
    [MaxLength(7)] public string TextColor { get; set; } = "#1f2937";
    [MaxLength(30)] public string Font { get; set; } = "Inter";
    public ButtonStyle ButtonStyle { get; set; }
}

public class LandingSection : ISortable
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public SectionType Type { get; set; }
    [MaxLength(120)] public string Title { get; set; } = "";
    [MaxLength(4000)] public string? Body { get; set; }
    [MaxLength(200)] public string? ImagePath { get; set; }
    public int SortOrder { get; set; }
    public List<SectionItem> Items { get; set; } = [];
}

/// <summary>One entry in a list-style section: a schedule slot, a speaker, a sponsor, an FAQ or a photo.</summary>
public class SectionItem : ISortable
{
    public int Id { get; set; }
    public int LandingSectionId { get; set; }
    public LandingSection LandingSection { get; set; } = null!;
    [MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(200)] public string? Subtitle { get; set; }
    [MaxLength(2000)] public string? Body { get; set; }
    [MaxLength(200)] public string? ImagePath { get; set; }
    public int SortOrder { get; set; }
}
