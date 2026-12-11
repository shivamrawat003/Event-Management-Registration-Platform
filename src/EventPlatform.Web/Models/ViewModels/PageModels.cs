using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Services;

namespace EventPlatform.Web.Models.ViewModels;

public record DashboardModel(
    int TotalEvents, int ActiveEvents, int TotalRegistrations,
    List<Event> Upcoming, List<Event> Past, List<Registration> Recent);

public record DailyCount(DateOnly Day, int Count);

public record EventOverviewModel(Event Event, string? ClosedReason, List<DailyCount> Daily);

/// <summary>The public landing page. Also used, read-only, for the organizer's preview.</summary>
public class EventPageModel
{
    public required Event Event { get; init; }
    public string? ClosedReason { get; init; }
    public bool IsPreview { get; init; }
    public FormSubmission Submission { get; init; } = new();
    public int? TicketCategoryId { get; init; }
    public string? FormError { get; init; }
}

/// <summary>Search box and filters on the participants page; the CSV export uses the same ones.</summary>
public class ParticipantFilter
{
    public string? Search { get; set; }
    public int? TicketId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int Page { get; set; } = 1;

    public bool IsActive => !string.IsNullOrWhiteSpace(Search) || TicketId.HasValue || From.HasValue || To.HasValue;

    public Dictionary<string, string?> ToRoute(int eventId, int? page = null) => new()
    {
        ["eventId"] = eventId.ToString(), ["Search"] = Search, ["TicketId"] = TicketId?.ToString(),
        ["From"] = From?.ToString("yyyy-MM-dd"), ["To"] = To?.ToString("yyyy-MM-dd"), ["Page"] = page?.ToString()
    };
}

public record ParticipantsModel(Event Event, ParticipantFilter Filter, List<Registration> Items, int Total, int PageCount);

public record AdminDashboardModel(int Organizations, int Events, int Registrations, List<AdminOrganizationRow> Rows);
public record AdminOrganizationRow(int Id, string Name, string Email, bool IsActive, int Events, int Registrations);
public record AdminEventsModel(List<Event> Events, string? Search);
