using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Auth;

public sealed class LoginRequestDto
{
    [Required]
    [MinLength(3)]
    [MaxLength(120)]
    public string Login { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
