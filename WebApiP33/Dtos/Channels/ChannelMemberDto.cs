namespace WebApiP33.Dtos.Channels;

public sealed class ChannelMemberDto
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public string Role { get; set; } = "subscriber";
    public DateTime JoinedAt { get; set; }
}
