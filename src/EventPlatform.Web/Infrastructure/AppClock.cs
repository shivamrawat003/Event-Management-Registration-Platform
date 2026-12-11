namespace EventPlatform.Web.Infrastructure;

/// <summary>
/// Event dates and registration windows are entered in one platform time zone (default: India).
/// Audit timestamps are stored in UTC. This class is the only place that converts between them.
/// </summary>
public class AppClock(TimeProvider time, IConfiguration config)
{
    private readonly TimeZoneInfo _zone =
        TimeZoneInfo.FindSystemTimeZoneById(config["App:TimeZone"] ?? "Asia/Kolkata");

    public DateTime UtcNow => time.GetUtcNow().UtcDateTime;
    public DateTime Now => ToLocal(UtcNow);
    public DateOnly Today => DateOnly.FromDateTime(Now);

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zone);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), _zone);
}
