namespace WebApiP33.Dtos.Users;

public sealed class NotificationSettingsDto
{
    public bool SoundEnabled { get; set; } = true;
    public bool MuteChats { get; set; }
}
