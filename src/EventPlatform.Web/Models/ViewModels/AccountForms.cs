using System.ComponentModel.DataAnnotations;

namespace EventPlatform.Web.Models.ViewModels;

public class SignUpForm
{
    [Required, StringLength(120, MinimumLength = 2), Display(Name = "Organization name")]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = "";

    [Required, RegularExpression(Patterns.Phone, ErrorMessage = "Enter a valid phone number.")]
    public string Phone { get; set; } = "";

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Use at least one letter and one number.")]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";

    [StringLength(1000), Display(Name = "About your organization")]
    public string? Description { get; set; }

    [Display(Name = "Logo")]
    public IFormFile? LogoFile { get; set; }
}

public class LoginForm
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public static class Patterns
{
    public const string Phone = @"^\+?[0-9][0-9\s\-()]{6,18}$";
    public const string HexColor = "^#[0-9a-fA-F]{6}$";
}
