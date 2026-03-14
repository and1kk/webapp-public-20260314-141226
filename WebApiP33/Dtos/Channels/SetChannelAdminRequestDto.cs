namespace WebApiP33.Dtos.Channels;

public sealed class SetChannelAdminRequestDto
{
    public string UserId { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
}
