using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Channels;

public sealed class CreateChannelRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(800)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(1024)]
    public string Avatar { get; set; } = string.Empty;

    public bool IsPrivate { get; set; }

    [MaxLength(64)]
    public string? Username { get; set; }
}
