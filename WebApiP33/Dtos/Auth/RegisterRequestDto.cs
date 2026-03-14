using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Auth;

public sealed class RegisterRequestDto
{
    [Required]
    [MinLength(3)]
    [MaxLength(32)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MinLength(2)]
    [MaxLength(40)]
    public string Nickname { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
