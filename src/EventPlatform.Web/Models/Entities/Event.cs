using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventPlatform.Web.Models.Entities;

public class Event
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    [MaxLength(120)] public string Name { get; set; } = "";
    /// <summary>Unique part of the public URL: /event/{slug}.</summary>
    [MaxLength(100)] public string Slug { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
    [MaxLength(50)] public string Category { get; set; } = "";
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public EventMode Mode { get; set; }
    /// <summary>Address for an offline event, platform name or link for an online one.</summary>
    [MaxLength(300)] public string Venue { get; set; } = "";
    [MaxLength(120)] public string OrganizerName { get; set; } = "";
    [MaxLength(200)] public string ContactEmail { get; set; } = "";
    [MaxLength(20)] public string ContactPhone { get; set; } = "";
    [MaxLength(200)] public string? BannerPath { get; set; }
    [MaxLength(200)] public string? LogoPath { get; set; }
    [MaxLength(300)] public string? VideoUrl { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Draft;
    /// <summary>Organizer closed registrations by hand.</summary>
    public bool RegistrationsClosed { get; set; }
    /// <summary>Platform admin hid the event from the public.</summary>
    public bool IsTakenDown { get; set; }

    /// <summary>Limit across all ticket categories. Null means "no limit beyond the categories".</summary>
    public int? MaxRegistrations { get; set; }
    /// <summary>Registration window, in the platform time zone.</summary>
    public DateTime? RegistrationOpensAt { get; set; }
    public DateTime? RegistrationClosesAt { get; set; }
    /// <summary>Kept in step with Registrations by RegistrationService, so capacity can be checked atomically.</summary>
    public int RegisteredCount { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public LandingPage LandingPage { get; set; } = null!;
    public List<LandingSection> Sections { get; set; } = [];
    public List<FormField> FormFields { get; set; } = [];
    public List<TicketCategory> TicketCategories { get; set; } = [];
    public List<Registration> Registrations { get; set; } = [];

    [NotMapped] public DateTime StartsAt => Date.ToDateTime(StartTime);
    [NotMapped] public DateTime EndsAt => Date.ToDateTime(EndTime);
    /// <summary>Registration ends at the chosen date, or when the event starts if none was chosen.</summary>
    [NotMapped] public DateTime EffectiveClosesAt => RegistrationClosesAt ?? StartsAt;

    /// <summary>Seats left for the whole event. Needs TicketCategories to be loaded.</summary>
    [NotMapped]
    public int SeatsRemaining
    {
        get
        {
            var inCategories = TicketCategories.Sum(t => t.SeatsRemaining);
            return MaxRegistrations is int max
                ? Math.Max(0, Math.Min(inCategories, max - RegisteredCount))
                : inCategories;
        }
    }
}

public class TicketCategory
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    [MaxLength(60)] public string Name { get; set; } = "";
    [MaxLength(200)] public string? Description { get; set; }
    public int Quantity { get; set; }
    /// <summary>Kept in step with Registrations by RegistrationService.</summary>
    public int RegisteredCount { get; set; }
    public int SortOrder { get; set; }

    [NotMapped] public int SeatsRemaining => Math.Max(0, Quantity - RegisteredCount);
}
