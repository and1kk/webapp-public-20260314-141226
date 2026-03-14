using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Users;

public sealed class UpdateAppearanceRequestDto
{
    [Required]
    [RegularExpression("^(light|dark|custom)$")]
    public string Theme { get; set; } = "light";

    [Required]
    public AppearanceSettingsDto Appearance { get; set; } = new();
}
