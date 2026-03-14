namespace WebApiP33.Dtos.Chats;

public sealed class ChatListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string EntityType { get; set; } = "chat";
    public bool IsChannel { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsGroup { get; set; }
    public string Avatar { get; set; } = string.Empty;
    public bool IsPrivate { get; set; }
    public string? Username { get; set; }
    public int SubscriberCount { get; set; }
    public string? MyRole { get; set; }
    public bool CanPost { get; set; }
    public string? LastMessage { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public string? LastMessageSenderNickname { get; set; }
    public int UnreadCount { get; set; }
    public List<string> AdminIds { get; set; } = [];
    public List<ChatParticipantDto> Participants { get; set; } = [];
}
