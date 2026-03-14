namespace WebApiP33.Dtos.Channels;

public class ChannelListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public bool IsPrivate { get; set; }
    public string? Username { get; set; }
    public int SubscriberCount { get; set; }
    public bool IsJoined { get; set; }
    public string? MyRole { get; set; }
    public bool CanPost { get; set; }
    public string? LastMessage { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public string? LastMessageAuthorName { get; set; }
}
