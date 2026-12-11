using System.Threading.RateLimiting;

namespace EventPlatform.Web.Infrastructure;

public static class RateLimits
{
    public const string Login = "login";
    public const string Registration = "registration";

    /// <summary>Slows down password guessing and registration spam, per IP address.</summary>
    public static IServiceCollection AddRateLimits(this IServiceCollection services, IConfiguration config) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            AddPerIp(Login, config.GetValue("App:LoginAttemptsPerMinute", 10));
            // Higher, because a whole campus may share one IP address.
            AddPerIp(Registration, config.GetValue("App:RegistrationsPerMinute", 60));

            void AddPerIp(string name, int limit) => options.AddPolicy(name, http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) }));
        });
}
