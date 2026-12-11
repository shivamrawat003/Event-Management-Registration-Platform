using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Data;

/// <summary>Creates the accounts configured under "Seed" and one sample event. Safe to run on every start.</summary>
public class DbSeeder(AppDbContext db, AppClock clock, IConfiguration config,
    IPasswordHasher<Organization> organizationHasher, IPasswordHasher<AdminUser> adminHasher)
{
    public async Task RunAsync()
    {
        var (adminEmail, adminPassword) = Account("Admin");
        if (adminEmail is not null && !await db.AdminUsers.AnyAsync(a => a.Email == adminEmail))
        {
            var admin = new AdminUser { Email = adminEmail };
            admin.PasswordHash = adminHasher.HashPassword(admin, adminPassword!);
            db.AdminUsers.Add(admin);
        }

        var (demoEmail, demoPassword) = Account("Demo");
        if (demoEmail is not null && !await db.Organizations.AnyAsync(o => o.Email == demoEmail))
        {
            var demo = new Organization
            {
                Name = "Northfield Tech Society", Email = demoEmail, Phone = "+91 98765 43210",
                Description = "Student-run technology events.", CreatedAtUtc = clock.UtcNow
            };
            demo.PasswordHash = organizationHasher.HashPassword(demo, demoPassword!);
            demo.Events.Add(SampleEvent(demo));
            db.Organizations.Add(demo);
        }
        await db.SaveChangesAsync();
    }

    private (string? Email, string? Password) Account(string name)
    {
        var email = config[$"Seed:{name}Email"];
        var password = config[$"Seed:{name}Password"];
        return string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)
            ? (null, null)
            : (email.Trim().ToLowerInvariant(), password);
    }

    private Event SampleEvent(Organization organizer)
    {
        var ev = new Event
        {
            Name = "TechFest 2027", Slug = "techfest-2027", Category = "College fest",
            Description = "Two tracks, one day: hands-on workshops in the morning and talks from working engineers in the afternoon.",
            Date = clock.Today.AddDays(45), StartTime = new(10, 0), EndTime = new(17, 0),
            Mode = EventMode.Offline, Venue = "Main Auditorium, Northfield Campus, Pune",
            OrganizerName = organizer.Name, ContactEmail = organizer.Email, ContactPhone = organizer.Phone,
            Status = EventStatus.Published, MaxRegistrations = 150, CreatedAtUtc = clock.UtcNow
        };
        LandingDefaults.Apply(ev);
        ev.LandingPage.Tagline = "A day of building, breaking and learning together";
        ev.LandingPage.Highlights = "Hands-on workshops\nTalks by working engineers\nFree for students";

        var schedule = LandingDefaults.Section(SectionType.Schedule, 2);
        schedule.Items =
        [
            new() { Title = "10:00 AM", Subtitle = "Opening keynote", SortOrder = 1 },
            new() { Title = "11:00 AM", Subtitle = "Workshops", Body = "Pick web, cloud or embedded.", SortOrder = 2 },
            new() { Title = "02:00 PM", Subtitle = "Talks and demos", SortOrder = 3 }
        ];
        var faq = LandingDefaults.Section(SectionType.Faq, 3);
        faq.Items =
        [
            new() { Title = "Is it free?", Body = "Yes. You only need to register.", SortOrder = 1 },
            new() { Title = "Do I need a laptop?", Body = "Only for the workshops.", SortOrder = 2 }
        ];
        ev.Sections = [ev.Sections[0], schedule, faq, ev.Sections[1], ev.Sections[2]];
        for (var i = 0; i < ev.Sections.Count; i++) ev.Sections[i].SortOrder = i + 1;

        var college = FormPresets.Create("College / University")!;
        college.SortOrder = 4;
        var year = FormPresets.Create("Year of study")!;
        year.SortOrder = 5;
        ev.FormFields.AddRange([college, year]);
        ev.TicketCategories =
        [
            new() { Name = "Student Pass", Description = "Bring your college ID", Quantity = 100, SortOrder = 1 },
            new() { Name = "General", Quantity = 50, SortOrder = 2 }
        ];
        return ev;
    }
}
