using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Messages;

public sealed class EditMessageRequestDto
{
    [Required]
    [MaxLength(4000)]
    public string Text { get; set; } = string.Empty;
}
