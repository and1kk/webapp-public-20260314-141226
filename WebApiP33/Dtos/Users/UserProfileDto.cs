namespace WebApiP33.Dtos.Users;

public sealed class UserProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string Theme { get; set; } = "light";
    public string AccentColor { get; set; } = "#2AABEE";
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeen { get; set; }
    public bool IsOnline { get; set; }
    public AppearanceSettingsDto Appearance { get; set; } = new();
    public NotificationSettingsDto Notifications { get; set; } = new();
    public PrivacySettingsDto Privacy { get; set; } = new();
}
