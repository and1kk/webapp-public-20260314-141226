using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Chats;

public sealed class AddParticipantsRequestDto
{
    [Required]
    [MinLength(1)]
    public List<string> ParticipantIds { get; set; } = [];
}
