using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using EventPlatform.Web.Models.Entities;

namespace EventPlatform.Web.Services;

/// <summary>What a visitor sent in, keyed by FormField.Id.</summary>
public class FormSubmission
{
    public Dictionary<int, string> Values { get; } = [];
    public Dictionary<int, IFormFile> Files { get; } = [];
    public Dictionary<int, string> Errors { get; } = [];
    public bool IsValid => Errors.Count == 0;

    public string ValueOf(FormField field) => Values.GetValueOrDefault(field.Id, "");
    public bool IsSelected(FormField field, string option) =>
        ValueOf(field).Split(RegistrationFormReader.OptionSeparator).Contains(option);
}

/// <summary>
/// Reads and validates a posted registration form against the fields the organizer defined.
/// The browser runs similar checks, but these are the ones that count.
/// </summary>
public static partial class RegistrationFormReader
{
    /// <summary>Joins several ticked checkboxes into one answer. Options cannot contain ";".</summary>
    public const string OptionSeparator = "; ";

    private const int LongTextLimit = 4000;
    private const int ShortTextLimit = 200;
    private static readonly EmailAddressAttribute EmailRule = new();

    public static string InputName(FormField field) => $"field_{field.Id}";

    public static FormSubmission Read(IEnumerable<FormField> fields, IFormCollection form)
    {
        var submission = new FormSubmission();
        foreach (var field in fields)
        {
            var error = field.Type == FieldType.File
                ? ReadFile(field, form, submission)
                : ReadValue(field, form, submission);
            if (error is not null) submission.Errors[field.Id] = error;
        }
        return submission;
    }

    private static string? ReadFile(FormField field, IFormCollection form, FormSubmission submission)
    {
        var file = form.Files.GetFile(InputName(field));
        if (file is null || file.Length == 0) return field.IsRequired ? $"{field.Label} is required." : null;
        submission.Files[field.Id] = file;
        return FileStorage.CheckFile(file, FileStorage.DocumentExtensions);
    }

    private static string? ReadValue(FormField field, IFormCollection form, FormSubmission submission)
    {
        var parts = form[InputName(field)].Select(v => v?.Trim() ?? "").Where(v => v.Length > 0);
        var value = string.Join(OptionSeparator, parts);
        if (field.Type == FieldType.Email) value = value.ToLowerInvariant();
        submission.Values[field.Id] = value;
        return Validate(field, value);
    }

    /// <summary>Returns an error message, or null when the value is valid.</summary>
    public static string? Validate(FormField field, string value)
    {
        if (value.Length == 0) return field.IsRequired ? $"{field.Label} is required." : null;

        switch (field.Type)
        {
            case FieldType.Email when !EmailRule.IsValid(value) || !value[(value.IndexOf('@') + 1)..].Contains('.'):
                return "Enter a valid email address.";

            case FieldType.Phone when !PhonePattern().IsMatch(value) || value.Count(char.IsAsciiDigit) is < 7 or > 15:
                return "Enter a valid phone number.";

            case FieldType.Date when !DateOnly.TryParseExact(value, "yyyy-MM-dd", out _):
                return "Enter a valid date.";

            case FieldType.Number:
                if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                    return "Enter a number.";
                if (number < field.MinValue) return $"Must be {field.MinValue:0.##} or more.";
                if (number > field.MaxValue) return $"Must be {field.MaxValue:0.##} or less.";
                return null;

            // Only accept options the organizer really offered: a hand-made request could contain anything.
            case FieldType.Dropdown or FieldType.Radio when field.Options.All(o => o.Text != value):
            case FieldType.Checkbox when value.Split(OptionSeparator).Any(v => field.Options.All(o => o.Text != v)):
                return "Choose one of the listed options.";
        }

        if (field.Type is FieldType.ShortText or FieldType.LongText && value.Length < field.MinLength)
            return $"Must be at least {field.MinLength} characters.";
        var limit = LengthLimit(field);
        return value.Length > limit ? $"Must be {limit} characters or fewer." : null;
    }

    public static int LengthLimit(FormField field)
    {
        var limit = field.Type is FieldType.LongText or FieldType.Checkbox ? LongTextLimit : ShortTextLimit;
        return field.MaxLength is int max ? Math.Min(max, limit) : limit;
    }

    [GeneratedRegex(@"^\+?[0-9][0-9\s\-()]*$")]
    private static partial Regex PhonePattern();
}
