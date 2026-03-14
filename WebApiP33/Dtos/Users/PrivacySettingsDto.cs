namespace WebApiP33.Dtos.Users;

public sealed class PrivacySettingsDto
{
    public string LastSeenVisibility { get; set; } = "everyone";
    public string WhoCanMessage { get; set; } = "everyone";
    public string ProfileVisibility { get; set; } = "everyone";
}
