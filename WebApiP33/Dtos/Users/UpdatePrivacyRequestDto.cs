using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Users;

public sealed class UpdatePrivacyRequestDto
{
    [Required]
    public PrivacySettingsDto Privacy { get; set; } = new();
}
