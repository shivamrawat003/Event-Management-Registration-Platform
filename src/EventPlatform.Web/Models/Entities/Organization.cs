using System.ComponentModel.DataAnnotations;

namespace EventPlatform.Web.Models.Entities;

public class Organization
{
    public int Id { get; set; }
    [MaxLength(120)] public string Name { get; set; } = "";
    /// <summary>Login name. Always stored in lower case.</summary>
    [MaxLength(200)] public string Email { get; set; } = "";
    [MaxLength(20)] public string Phone { get; set; } = "";
    [MaxLength(300)] public string PasswordHash { get; set; } = "";
    [MaxLength(200)] public string? LogoPath { get; set; }
    [MaxLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }

    public List<Event> Events { get; set; } = [];
}

public class AdminUser
{
    public int Id { get; set; }
    [MaxLength(200)] public string Email { get; set; } = "";
    [MaxLength(300)] public string PasswordHash { get; set; } = "";
}
