using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EventPlatform.Web.Services;

public class SmtpSettings
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string FromEmail { get; set; } = "no-reply@eventhub.local";
    public string FromName { get; set; } = "EventHub";
}

public interface IEmailSender
{
    Task SendAsync(string toEmail, string toName, string subject, string html);
}

/// <summary>
/// Sends through SMTP when Smtp:Host is configured. Otherwise writes an .eml file to App_Data/outbox,
/// so the app can be tried without a mail account.
/// </summary>
public class EmailSender(SmtpSettings settings, IWebHostEnvironment env) : IEmailSender
{
    public async Task SendAsync(string toEmail, string toName, string subject, string html)
    {
        var message = new MimeMessage { Subject = subject, Body = new BodyBuilder { HtmlBody = html }.ToMessageBody() };
        message.From.Add(new MailboxAddress(settings.FromName, settings.FromEmail));
        message.To.Add(new MailboxAddress(toName, toEmail));

        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            var outbox = Directory.CreateDirectory(Path.Combine(env.ContentRootPath, "App_Data", "outbox"));
            await message.WriteToAsync(Path.Combine(outbox.FullName, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.eml"));
            return;
        }

        using var client = new SmtpClient { Timeout = 10_000 };
        await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.Auto);
        if (!string.IsNullOrEmpty(settings.User))
            await client.AuthenticateAsync(settings.User, settings.Password ?? "");
        await client.SendAsync(message);
        await client.DisconnectAsync(quit: true);
    }
}
