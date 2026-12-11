using System.ComponentModel.DataAnnotations;

namespace EventPlatform.Web.Models.Entities;

/// <summary>One question on an event's registration form.</summary>
public class FormField : ISortable
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    [MaxLength(120)] public string Label { get; set; } = "";
    public FieldType Type { get; set; }
    public SystemField SystemField { get; set; }
    public bool IsRequired { get; set; }
    [MaxLength(120)] public string? Placeholder { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Removed from the form, but kept because earlier registrations answered it.</summary>
    public bool IsArchived { get; set; }
    public List<FormFieldOption> Options { get; set; } = [];
}

public class FormFieldOption
{
    public int Id { get; set; }
    public int FormFieldId { get; set; }
    public FormField FormField { get; set; } = null!;
    [MaxLength(100)] public string Text { get; set; } = "";
    public int SortOrder { get; set; }
}

public class Registration
{
    public int Id { get; set; }
    /// <summary>Public, unguessable registration ID, e.g. REG-7KQ2M9XATB.</summary>
    [MaxLength(20)] public string Code { get; set; } = "";
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public int TicketCategoryId { get; set; }
    public TicketCategory TicketCategory { get; set; } = null!;

    // Copies of the system fields, so participants can be searched with an index.
    [MaxLength(200)] public string FullName { get; set; } = "";
    [MaxLength(200)] public string Email { get; set; } = "";
    [MaxLength(30)] public string? Phone { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public bool ConfirmationEmailSent { get; set; }
    public List<RegistrationAnswer> Answers { get; set; } = [];
}

public class RegistrationAnswer
{
    public int Id { get; set; }
    public int RegistrationId { get; set; }
    public Registration Registration { get; set; } = null!;
    public int FormFieldId { get; set; }
    public FormField FormField { get; set; } = null!;
    /// <summary>The label as the participant saw it, even if the organizer renames the field later.</summary>
    [MaxLength(120)] public string FieldLabel { get; set; } = "";
    [MaxLength(4000)] public string Value { get; set; } = "";
    /// <summary>For file fields: name of the stored file. Value then holds the original file name.</summary>
    [MaxLength(100)] public string? StoredFileName { get; set; }
}
