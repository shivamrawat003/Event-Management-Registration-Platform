using EventPlatform.Web.Data;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models.Entities;
using EventPlatform.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Copies .env (if there is one, here or in a parent folder) into environment variables.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute())); // CSRF check on every POST

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(config.GetConnectionString("Default")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(Auth.Configure);
builder.Services.AddRateLimits(config);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AppClock>();
builder.Services.AddSingleton<FileStorage>();
builder.Services.AddSingleton<IPasswordHasher<Organization>, PasswordHasher<Organization>>();
builder.Services.AddSingleton<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
builder.Services.AddSingleton(config.GetSection("Smtp").Get<SmtpSettings>() ?? new SmtpSettings());
builder.Services.AddSingleton<IEmailSender, EmailSender>();
builder.Services.AddSingleton<ConfirmationEmail>();
builder.Services.AddScoped<SlugService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<DbSeeder>();

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing")) // tests create their own database
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().RunAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/error/{0}");

app.Use((context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "SAMEORIGIN"; // the page builder previews in a same-site frame
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    return next();
});

app.UseStaticFiles(); // images uploaded while the app runs
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();
app.MapControllers().WithStaticAssets();

app.Run();

/// <summary>Lets the test project start the app.</summary>
public partial class Program;
