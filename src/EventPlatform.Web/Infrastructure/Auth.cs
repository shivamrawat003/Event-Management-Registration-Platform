using System.Security.Claims;
using EventPlatform.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace EventPlatform.Web.Infrastructure;

public static class Roles
{
    public const string Organization = "Organization";
    public const string Admin = "Admin";
}

public static class Auth
{
    public static int GetId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static Task SignInAsync(HttpContext http, int id, string name, string role)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, id.ToString()),
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Role, role)
        ];
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return http.SignInAsync(new ClaimsPrincipal(identity));
    }

    public static void Configure(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "eventhub.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = "/account/login";
        options.AccessDeniedPath = "/account/login";

        // Admin pages have their own sign-in form.
        options.Events.OnRedirectToLogin = context =>
        {
            var isAdminPage = context.Request.Path.StartsWithSegments("/admin");
            context.Response.Redirect(isAdminPage
                ? context.RedirectUri.Replace("/account/login", "/admin/login")
                : context.RedirectUri);
            return Task.CompletedTask;
        };

        // A deactivated organization loses access at once, not when its cookie expires.
        options.Events.OnValidatePrincipal = async context =>
        {
            if (!context.Principal!.IsInRole(Roles.Organization)) return;
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var id = context.Principal.GetId();
            if (await db.Organizations.AnyAsync(o => o.Id == id && o.IsActive)) return;
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        };
    }
}
