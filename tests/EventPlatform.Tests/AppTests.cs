using System.Net;
using System.Text.RegularExpressions;
using EventPlatform.Web.Data;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventPlatform.Tests;

/// <summary>Runs the real app in memory, with SQLite instead of SQL Server and a fake mail server.</summary>
public class TestApp : WebApplicationFactory<Program>
{
    public const string Password = "Passw0rd!";
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("App:LoginAttemptsPerMinute", "1000");
        builder.UseSetting("App:RegistrationsPerMinute", "1000");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    public T WithDb<T>(Func<AppDbContext, T> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
        return action(db);
    }

    /// <summary>Adds an organization with one published event.</summary>
    public Event AddEvent(string name, int seats = 10, Action<Event>? change = null) => WithDb(db =>
    {
        var organization = new Organization { Name = name, Email = $"{name}@example.com", Phone = "9876543210" };
        organization.PasswordHash = new PasswordHasher<Organization>().HashPassword(organization, Password);
        var ev = new Event
        {
            Organization = organization, Name = name, Slug = name, Description = "About", Category = "Other",
            Date = DateOnly.FromDateTime(DateTime.Today).AddDays(30), StartTime = new(10, 0), EndTime = new(12, 0),
            Venue = "Hall", OrganizerName = name, ContactEmail = "a@example.com", ContactPhone = "9876543210",
            Status = EventStatus.Published
        };
        LandingDefaults.Apply(ev);
        ev.TicketCategories[0].Quantity = seats;
        change?.Invoke(ev);
        db.Events.Add(ev);
        db.SaveChanges();
        return ev;
    });

    public HttpClient Browser() => CreateClient(new() { AllowAutoRedirect = false });

    public async Task<HttpClient> LoginAsync(Event ev)
    {
        var browser = Browser();
        var response = await PostAsync(browser, "/account/login", "/account/login",
            new() { ["Email"] = $"{ev.Name}@example.com", ["Password"] = Password });
        Assert.Equal("/dashboard", response.Headers.Location?.ToString());
        return browser;
    }

    /// <summary>Opens a page for its anti-forgery token, then posts a form with it.</summary>
    public static async Task<HttpResponseMessage> PostAsync(
        HttpClient browser, string formPage, string url, Dictionary<string, string> values)
    {
        var html = await browser.GetStringAsync(formPage);
        var token = Regex.Match(html, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        return await browser.PostAsync(url, new FormUrlEncodedContent(
            new Dictionary<string, string>(values) { ["__RequestVerificationToken"] = token }));
    }

    public async Task<HttpResponseMessage> RegisterAsync(Event ev, string email, string phone = "9876543210")
    {
        string Field(SystemField f) => $"field_{ev.FormFields.First(x => x.SystemField == f).Id}";
        return await PostAsync(Browser(), $"/event/{ev.Slug}", $"/event/{ev.Slug}", new()
        {
            ["ticketCategoryId"] = ev.TicketCategories[0].Id.ToString(),
            [Field(SystemField.FullName)] = "Asha Rao",
            [Field(SystemField.Email)] = email,
            [Field(SystemField.Phone)] = phone
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}

public class FakeEmailSender : IEmailSender
{
    public List<string> Recipients { get; } = [];
    public Task SendAsync(string toEmail, string toName, string subject, string html)
    {
        Recipients.Add(toEmail);
        return Task.CompletedTask;
    }
}

public class AccessControlTests(TestApp app) : IClassFixture<TestApp>
{
    [Theory]
    [InlineData("")]
    [InlineData("/edit")]
    [InlineData("/preview")]
    [InlineData("/page")]
    [InlineData("/form")]
    [InlineData("/tickets")]
    [InlineData("/participants")]
    [InlineData("/participants/export")]
    public async Task An_organization_cannot_open_another_ones_event(string page)
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var mine = app.AddEvent("mine" + id);
        var theirs = app.AddEvent("theirs" + id);
        var browser = await app.LoginAsync(mine);

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/events/{mine.Id}{page}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/events/{theirs.Id}{page}")).StatusCode);
    }

    [Fact]
    public async Task An_organization_cannot_change_another_ones_event()
    {
        var mine = app.AddEvent("attacker");
        var theirs = app.AddEvent("victim");
        var browser = await app.LoginAsync(mine);

        var response = await TestApp.PostAsync(browser, "/dashboard", $"/events/{theirs.Id}/cancel", []);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        // Own event in the URL, someone else's ticket: must not work either.
        var ticket = theirs.TicketCategories[0].Id;
        response = await TestApp.PostAsync(browser, "/dashboard", $"/events/{mine.Id}/tickets/{ticket}",
            new() { ["Name"] = "Hacked", ["Quantity"] = "1" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var after = app.WithDb(db => db.Events.Include(e => e.TicketCategories).First(e => e.Id == theirs.Id));
        Assert.Equal(EventStatus.Published, after.Status);
        Assert.Equal("General", after.TicketCategories[0].Name);
    }

    [Theory]
    [InlineData("/dashboard", "/account/login")]
    [InlineData("/admin", "/admin/login")]
    public async Task Signed_out_visitors_are_sent_to_log_in(string page, string loginPage)
    {
        app.WithDb(_ => 0);
        var response = await app.Browser().GetAsync(page);
        Assert.Equal(loginPage, response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task An_organization_is_not_an_admin()
    {
        var browser = await app.LoginAsync(app.AddEvent("notadmin"));
        Assert.NotEqual(HttpStatusCode.OK, (await browser.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Deactivating_an_organization_signs_it_out()
    {
        var ev = app.AddEvent("deactivated");
        var browser = await app.LoginAsync(ev);
        app.WithDb(db => db.Organizations.Where(o => o.Id == ev.OrganizationId)
            .ExecuteUpdate(s => s.SetProperty(o => o.IsActive, false)));

        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/event/{ev.Slug}")).StatusCode);
    }
}

public class RegistrationTests(TestApp app) : IClassFixture<TestApp>
{
    [Fact]
    public async Task A_visitor_can_register_and_gets_an_email()
    {
        var ev = app.AddEvent("happy");
        var response = await app.RegisterAsync(ev, "Asha@Example.com");

        Assert.StartsWith("/registration/REG-", response.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await app.Browser().GetAsync(response.Headers.Location)).StatusCode);
        Assert.Contains("asha@example.com", app.Emails.Recipients);

        var saved = app.WithDb(db => db.Registrations.Include(r => r.Answers).Single(r => r.EventId == ev.Id));
        Assert.Equal("Asha Rao", saved.FullName);
        Assert.Equal(3, saved.Answers.Count);
        Assert.True(saved.ConfirmationEmailSent);
        Assert.Equal(1, app.WithDb(db => db.Events.Find(ev.Id)!.RegisteredCount));
    }

    [Fact]
    public async Task The_same_email_cannot_register_twice()
    {
        var ev = app.AddEvent("twice");
        await app.RegisterAsync(ev, "a@example.com");
        var response = await app.RegisterAsync(ev, "A@example.com");

        Assert.Contains("already registered", await response.Content.ReadAsStringAsync());
        Assert.Equal(1, app.WithDb(db => db.Events.Find(ev.Id)!.RegisteredCount));
    }

    [Fact]
    public async Task Registration_stops_when_seats_run_out()
    {
        var ev = app.AddEvent("full", seats: 1);
        Assert.Equal(HttpStatusCode.Redirect, (await app.RegisterAsync(ev, "a@example.com")).StatusCode);

        var page = await app.Browser().GetStringAsync($"/event/{ev.Slug}");
        Assert.Contains("All seats are taken.", page);
    }

    [Fact]
    public async Task Invalid_answers_are_refused_by_the_server()
    {
        var ev = app.AddEvent("invalid");
        var response = await app.RegisterAsync(ev, "not-an-email", phone: "abc");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Enter a valid email address.", html);
        Assert.Contains("Enter a valid phone number.", html);
        Assert.Equal(0, app.WithDb(db => db.Registrations.Count(r => r.EventId == ev.Id)));
    }

    [Fact]
    public async Task Field_options_can_be_replaced()
    {
        var ev = app.AddEvent("options", change: e => e.FormFields.Add(
            new() { Label = "Size", Type = FieldType.Dropdown, SortOrder = 4, Options = [new() { Text = "S" }] }));
        var browser = await app.LoginAsync(ev);
        var field = ev.FormFields.Single(f => f.Label == "Size");
        await TestApp.PostAsync(browser, $"/events/{ev.Id}/form", $"/events/{ev.Id}/form/{field.Id}",
            new() { ["Label"] = "Shirt", ["Type"] = "Dropdown", ["OptionsText"] = "M\nL" });

        var saved = app.WithDb(db => db.FormFields.Include(f => f.Options).Single(f => f.Id == field.Id));
        Assert.Equal("Shirt", saved.Label);
        Assert.Equal(["M", "L"], saved.Options.OrderBy(o => o.SortOrder).Select(o => o.Text));
    }

    [Fact]
    public async Task Drafts_are_private()
    {
        var ev = app.AddEvent("draft", change: e => e.Status = EventStatus.Draft);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Browser().GetAsync($"/event/{ev.Slug}")).StatusCode);
    }

    [Fact]
    public async Task What_visitors_type_is_escaped()
    {
        var ev = app.AddEvent("xss", change: e => e.Sections[0].Body = "<script>alert(1)</script>");
        var html = await app.Browser().GetStringAsync($"/event/{ev.Slug}");
        Assert.DoesNotContain("<script>alert(1)</script>", html);
    }

    [Fact]
    public async Task A_post_without_the_antiforgery_token_is_refused()
    {
        var ev = app.AddEvent("csrf");
        var response = await app.Browser().PostAsync($"/event/{ev.Slug}", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
