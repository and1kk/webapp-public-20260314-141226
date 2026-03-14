using WebApiP33.Dtos.Common;
using WebApiP33.Dtos.Users;

namespace WebApiP33.Dtos.Messages;

public sealed class MessageDto
{
    public string Id { get; set; } = string.Empty;
    public string? ChatId { get; set; }
    public string? ChannelId { get; set; }
    public string Scope { get; set; } = "chat";
    public string Text { get; set; } = string.Empty;
    public List<AttachmentDto> Attachments { get; set; } = [];
    public bool IsEdited { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public bool DeletedByAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
    public UserSummaryDto Sender { get; set; } = new();
}
