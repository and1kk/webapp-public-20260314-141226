using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Users;

public sealed class UpdateThemeRequestDto
{
    [Required]
    [RegularExpression("^(light|dark|custom)$")]
    public string Theme { get; set; } = "light";
}
