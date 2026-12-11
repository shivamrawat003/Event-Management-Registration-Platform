using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Services;

namespace EventPlatform.Tests;

public class FieldValidationTests
{
    [Theory]
    [InlineData(FieldType.Email, "asha@example.com", true)]
    [InlineData(FieldType.Email, "asha@example", false)]
    [InlineData(FieldType.Email, "not an email", false)]
    [InlineData(FieldType.Phone, "+91 98765 43210", true)]
    [InlineData(FieldType.Phone, "12345", false)]
    [InlineData(FieldType.Phone, "98765abcde", false)]
    [InlineData(FieldType.Number, "42", true)]
    [InlineData(FieldType.Number, "forty", false)]
    [InlineData(FieldType.Date, "2027-02-14", true)]
    [InlineData(FieldType.Date, "14/02/2027", false)]
    public void Checks_the_format_of_each_type(FieldType type, string value, bool isValid)
    {
        var field = new FormField { Label = "Question", Type = type };
        Assert.Equal(isValid, RegistrationFormReader.Validate(field, value) is null);
    }

    [Fact]
    public void Empty_answers_are_only_allowed_for_optional_fields()
    {
        Assert.Null(RegistrationFormReader.Validate(new FormField { Type = FieldType.Email }, ""));
        Assert.Equal("City is required.",
            RegistrationFormReader.Validate(new FormField { Label = "City", IsRequired = true }, ""));
    }

    [Theory]
    [InlineData(FieldType.Dropdown, "Tea", true)]
    [InlineData(FieldType.Radio, "Juice", false)]
    [InlineData(FieldType.Checkbox, "Tea; Coffee", true)]
    [InlineData(FieldType.Checkbox, "Tea; Juice", false)]
    public void Only_offered_options_are_accepted(FieldType type, string value, bool isValid)
    {
        var field = new FormField { Type = type, Options = [new() { Text = "Tea" }, new() { Text = "Coffee" }] };
        Assert.Equal(isValid, RegistrationFormReader.Validate(field, value) is null);
    }

    [Fact]
    public void Custom_limits_are_enforced()
    {
        var text = new FormField { Type = FieldType.ShortText, MinLength = 3, MaxLength = 5 };
        Assert.NotNull(RegistrationFormReader.Validate(text, "ab"));
        Assert.Null(RegistrationFormReader.Validate(text, "abcd"));
        Assert.NotNull(RegistrationFormReader.Validate(text, "abcdef"));

        var age = new FormField { Type = FieldType.Number, MinValue = 18, MaxValue = 60 };
        Assert.NotNull(RegistrationFormReader.Validate(age, "17"));
        Assert.Null(RegistrationFormReader.Validate(age, "18"));
        Assert.NotNull(RegistrationFormReader.Validate(age, "61"));
    }
}

public class ClosedReasonTests
{
    private static readonly DateTime Now = new(2027, 1, 10, 12, 0, 0);

    private static Event OpenEvent() => new()
    {
        Status = EventStatus.Published, Organization = new() { IsActive = true },
        Date = new(2027, 1, 20), StartTime = new(10, 0), EndTime = new(12, 0),
        TicketCategories = [new() { Quantity = 2 }]
    };

    [Fact]
    public void A_published_event_with_seats_is_open() =>
        Assert.Null(RegistrationService.GetClosedReason(OpenEvent(), Now));

    public static TheoryData<string, Action<Event>> Reasons => new()
    {
        { "cancelled", e => e.Status = EventStatus.Cancelled },
        { "not open", e => e.Status = EventStatus.Draft },
        { "not open", e => e.IsTakenDown = true },
        { "not open", e => e.Organization.IsActive = false },
        { "organizer has closed", e => e.RegistrationsClosed = true },
        { "have ended", e => e.RegistrationClosesAt = Now },
        { "have ended", e => e.Date = new(2027, 1, 9) },
        { "open on", e => e.RegistrationOpensAt = Now.AddHours(1) },
        { "seats are taken", e => e.TicketCategories[0].RegisteredCount = 2 },
        { "seats are taken", e => { e.MaxRegistrations = 1; e.RegisteredCount = 1; } }
    };

    [Theory, MemberData(nameof(Reasons))]
    public void Explains_why_registration_is_closed(string expected, Action<Event> change)
    {
        var ev = OpenEvent();
        change(ev);
        Assert.Contains(expected, RegistrationService.GetClosedReason(ev, Now));
    }
}

public class HelperTests
{
    [Theory]
    [InlineData("TechFest 2027!", "techfest-2027")]
    [InlineData("  Café & Code  ", "cafe-code")]
    [InlineData("!!!", "event")]
    public void Slugs_are_readable(string name, string expected) => Assert.Equal(expected, SlugService.Slugify(name));

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("+91 98765 43210", "+91 98765 43210")]
    public void Csv_cells_are_escaped(string value, string expected) => Assert.Equal(expected, CsvWriter.Escape(value));

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", true)]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", true)]
    [InlineData("https://vimeo.com/123456", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("https://evil.example/?u=https://youtu.be/dQw4w9WgXcQ", false)]
    public void Only_known_video_sites_are_embedded(string url, bool allowed) =>
        Assert.Equal(allowed, LandingDefaults.VideoEmbedUrl(url) is not null);

    [Fact]
    public void Move_swaps_neighbours_and_ignores_the_ends()
    {
        List<FormField> fields = [new() { Id = 1, SortOrder = 1 }, new() { Id = 2, SortOrder = 2 }];
        fields.Move(2, up: true);
        Assert.Equal([2, 1], fields.OrderBy(f => f.SortOrder).Select(f => f.Id));
        fields.Move(2, up: true);
        Assert.Equal([2, 1], fields.OrderBy(f => f.SortOrder).Select(f => f.Id));
    }
}
