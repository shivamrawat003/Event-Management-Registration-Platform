using EventPlatform.Web.Models.Entities;

namespace EventPlatform.Web.Services;

/// <summary>Commonly asked questions the organizer can add with one click.</summary>
public static class FormPresets
{
    private static readonly Dictionary<string, Func<FormField>> Presets = new()
    {
        ["Phone"] = () => new() { Type = FieldType.Phone, SystemField = SystemField.Phone },
        ["College / University"] = () => new() { Type = FieldType.ShortText },
        ["Course / Branch"] = () => new() { Type = FieldType.ShortText },
        ["Year of study"] = () => WithOptions(FieldType.Dropdown, "1st year", "2nd year", "3rd year", "4th year", "Other"),
        ["Company"] = () => new() { Type = FieldType.ShortText },
        ["Designation"] = () => new() { Type = FieldType.ShortText },
        ["Age"] = () => new() { Type = FieldType.Number, MinValue = 1, MaxValue = 120 },
        ["Gender"] = () => WithOptions(FieldType.Radio, "Female", "Male", "Non-binary", "Prefer not to say"),
        ["Address"] = () => new() { Type = FieldType.LongText }
    };

    public static IEnumerable<string> Names => Presets.Keys;

    public static FormField? Create(string name)
    {
        if (!Presets.TryGetValue(name, out var create)) return null;
        var field = create();
        field.Label = name;
        return field;
    }

    private static FormField WithOptions(FieldType type, params string[] options) => new()
    {
        Type = type,
        Options = options.Select((text, i) => new FormFieldOption { Text = text, SortOrder = i }).ToList()
    };
}
