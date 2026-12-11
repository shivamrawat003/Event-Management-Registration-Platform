using System.ComponentModel.DataAnnotations;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Services;

namespace EventPlatform.Web.Models.ViewModels;

/// <summary>Step 1: basic details and media.</summary>
public class EventForm : IValidatableObject
{
    [Required, StringLength(120, MinimumLength = 3), Display(Name = "Event name")]
    public string Name { get; set; } = "";

    [Required, StringLength(4000)]
    public string Description { get; set; } = "";

    [Required, StringLength(50)]
    public string Category { get; set; } = "";

    [Required]
    public DateOnly? Date { get; set; }

    [Required, Display(Name = "Start time")]
    public TimeOnly? StartTime { get; set; }

    [Required, Display(Name = "End time")]
    public TimeOnly? EndTime { get; set; }

    public EventMode Mode { get; set; }

    [Required, StringLength(300), Display(Name = "Venue or online link")]
    public string Venue { get; set; } = "";

    [Required, StringLength(120), Display(Name = "Organizer name")]
    public string OrganizerName { get; set; } = "";

    [Required, EmailAddress, StringLength(200), Display(Name = "Contact email")]
    public string ContactEmail { get; set; } = "";

    [Required, RegularExpression(Patterns.Phone, ErrorMessage = "Enter a valid phone number."), Display(Name = "Contact phone")]
    public string ContactPhone { get; set; } = "";

    [StringLength(300), Display(Name = "Promotional video")]
    public string? VideoUrl { get; set; }

    [Display(Name = "Event banner")]
    public IFormFile? BannerFile { get; set; }

    [Display(Name = "Event logo")]
    public IFormFile? LogoFile { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndTime <= StartTime)
            yield return new ValidationResult("The end time must be after the start time.", [nameof(EndTime)]);
        if (!string.IsNullOrWhiteSpace(VideoUrl) && LandingDefaults.VideoEmbedUrl(VideoUrl) is null)
            yield return new ValidationResult("Paste a YouTube or Vimeo link.", [nameof(VideoUrl)]);
    }

    public static EventForm From(Event ev) => new()
    {
        Name = ev.Name, Description = ev.Description, Category = ev.Category, Date = ev.Date,
        StartTime = ev.StartTime, EndTime = ev.EndTime, Mode = ev.Mode, Venue = ev.Venue,
        OrganizerName = ev.OrganizerName, ContactEmail = ev.ContactEmail, ContactPhone = ev.ContactPhone,
        VideoUrl = ev.VideoUrl
    };

    public void CopyTo(Event ev)
    {
        ev.Name = Name.Trim();
        ev.Description = Description.Trim();
        ev.Category = Category;
        ev.Date = Date!.Value;
        ev.StartTime = StartTime!.Value;
        ev.EndTime = EndTime!.Value;
        ev.Mode = Mode;
        ev.Venue = Venue.Trim();
        ev.OrganizerName = OrganizerName.Trim();
        ev.ContactEmail = ContactEmail.Trim();
        ev.ContactPhone = ContactPhone.Trim();
        ev.VideoUrl = VideoUrl?.Trim();
    }
}

/// <summary>Step 2: page text and theme.</summary>
public class LandingPageForm : IValidatableObject
{
    public LandingTemplate Template { get; set; }
    [Required, StringLength(150)] public string Headline { get; set; } = "";
    [StringLength(250)] public string? Tagline { get; set; }
    [StringLength(1000)] public string? Highlights { get; set; }
    [Required, RegularExpression(Patterns.HexColor, ErrorMessage = "Choose a valid color.")] public string PrimaryColor { get; set; } = "";
    [Required, RegularExpression(Patterns.HexColor, ErrorMessage = "Choose a valid color.")] public string BackgroundColor { get; set; } = "";
    [Required, RegularExpression(Patterns.HexColor, ErrorMessage = "Choose a valid color.")] public string TextColor { get; set; } = "";
    [Required] public string Font { get; set; } = "";
    public ButtonStyle ButtonStyle { get; set; }
    public IFormFile? BannerFile { get; set; }
    public bool RemoveBanner { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!LandingDefaults.Fonts.ContainsKey(Font))
            yield return new ValidationResult("Choose one of the listed fonts.", [nameof(Font)]);
    }

    public void CopyTo(LandingPage page)
    {
        page.Template = Template;
        page.Headline = Headline.Trim();
        page.Tagline = Tagline?.Trim();
        page.Highlights = Highlights?.Trim();
        page.PrimaryColor = PrimaryColor;
        page.BackgroundColor = BackgroundColor;
        page.TextColor = TextColor;
        page.Font = Font;
        page.ButtonStyle = ButtonStyle;
    }
}

public class SectionForm
{
    [Required, StringLength(120)] public string Title { get; set; } = "";
    [StringLength(4000)] public string? Body { get; set; }
    public IFormFile? ImageFile { get; set; }
    public bool RemoveImage { get; set; }
}

public class SectionItemForm
{
    /// <summary>Null when adding.</summary>
    public int? ItemId { get; set; }
    [StringLength(200)] public string? Title { get; set; }
    [StringLength(200)] public string? Subtitle { get; set; }
    [StringLength(2000)] public string? Body { get; set; }
    public IFormFile? ImageFile { get; set; }
}

/// <summary>Step 3: one registration form field.</summary>
public class FieldForm : IValidatableObject
{
    [Required, StringLength(120)] public string Label { get; set; } = "";
    public FieldType Type { get; set; }
    public bool IsRequired { get; set; }
    [StringLength(120)] public string? Placeholder { get; set; }
    /// <summary>One option per line.</summary>
    [StringLength(4000)] public string? OptionsText { get; set; }
    [Range(0, 4000)] public int? MinLength { get; set; }
    [Range(1, 4000)] public int? MaxLength { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Type.HasOptions() && Options().Count == 0)
            yield return new ValidationResult("Add at least one option.", [nameof(OptionsText)]);
        if (Options().Any(o => o.Length > 100))
            yield return new ValidationResult("Each option must be 100 characters or fewer.", [nameof(OptionsText)]);
        if (MinLength > MaxLength)
            yield return new ValidationResult("Minimum length cannot be more than maximum length.", [nameof(MinLength)]);
        if (MinValue > MaxValue)
            yield return new ValidationResult("Minimum value cannot be more than maximum value.", [nameof(MinValue)]);
    }

    public List<string> Options() => (OptionsText ?? "").Split('\n')
        .Select(o => o.Replace(';', ',').Trim()).Where(o => o.Length > 0).Distinct().ToList();

    public void CopyTo(FormField field)
    {
        field.Label = Label.Trim();
        field.Placeholder = Placeholder?.Trim();
        field.IsRequired = IsRequired;
        var isText = field.Type is FieldType.ShortText or FieldType.LongText;
        field.MinLength = isText ? MinLength : null;
        field.MaxLength = isText ? MaxLength : null;
        field.MinValue = field.Type == FieldType.Number ? MinValue : null;
        field.MaxValue = field.Type == FieldType.Number ? MaxValue : null;
        field.Options.Clear();
        if (field.Type.HasOptions())
            field.Options.AddRange(Options().Select((text, i) => new FormFieldOption { Text = text, SortOrder = i }));
    }
}

/// <summary>Step 4: one ticket category.</summary>
public class TicketForm
{
    [Required, StringLength(60)] public string Name { get; set; } = "";
    [StringLength(200)] public string? Description { get; set; }
    [Range(1, 100000)] public int Quantity { get; set; }
}

public class CapacityForm : IValidatableObject
{
    [Range(1, 1000000)] public int? MaxRegistrations { get; set; }
    public DateTime? RegistrationOpensAt { get; set; }
    public DateTime? RegistrationClosesAt { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (RegistrationClosesAt <= RegistrationOpensAt)
            yield return new ValidationResult("Registrations must close after they open.", [nameof(RegistrationClosesAt)]);
    }
}
