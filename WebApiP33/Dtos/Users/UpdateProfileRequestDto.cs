using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Users;

public sealed class UpdateProfileRequestDto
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
    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(400)]
    public string Bio { get; set; } = string.Empty;

    [MaxLength(600)]
    public string Avatar { get; set; } = string.Empty;
}
