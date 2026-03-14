using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Chats;

public sealed class CreateGroupChatRequestDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(70)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public List<string> ParticipantIds { get; set; } = [];
}
