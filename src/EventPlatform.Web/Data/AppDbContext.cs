using EventPlatform.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<LandingPage> LandingPages => Set<LandingPage>();
    public DbSet<LandingSection> LandingSections => Set<LandingSection>();
    public DbSet<SectionItem> SectionItems => Set<SectionItem>();
    public DbSet<FormField> FormFields => Set<FormField>();
    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<RegistrationAnswer> RegistrationAnswers => Set<RegistrationAnswer>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Enums are stored as text so the tables are readable in SSMS.
        builder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Organization>().HasIndex(o => o.Email).IsUnique();
        model.Entity<AdminUser>().HasIndex(a => a.Email).IsUnique();

        model.Entity<Event>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Organization).WithMany(o => o.Events).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LandingPage).WithOne(p => p.Event).HasForeignKey<LandingPage>(p => p.EventId);
            // Last line of defence against overbooking, below the checks in RegistrationService.
            e.ToTable(t => t.HasCheckConstraint("CK_Events_Capacity",
                "[MaxRegistrations] IS NULL OR [RegisteredCount] <= [MaxRegistrations]"));
        });

        model.Entity<TicketCategory>(t =>
        {
            t.HasIndex(x => new { x.EventId, x.Name }).IsUnique();
            t.ToTable(b => b.HasCheckConstraint("CK_TicketCategories_Capacity",
                "[RegisteredCount] >= 0 AND [RegisteredCount] <= [Quantity]"));
        });

        // SQL Server rejects several cascade paths to one table. Registrations are therefore "Restrict":
        // an event that has participants can be cancelled, but not deleted.
        model.Entity<Registration>(r =>
        {
            r.HasIndex(x => x.Code).IsUnique();
            r.HasIndex(x => new { x.EventId, x.Email }).IsUnique();
            r.HasIndex(x => new { x.EventId, x.CreatedAtUtc });
            r.HasOne(x => x.Event).WithMany(e => e.Registrations).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.TicketCategory).WithMany().OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RegistrationAnswer>()
            .HasOne(a => a.FormField).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
}
