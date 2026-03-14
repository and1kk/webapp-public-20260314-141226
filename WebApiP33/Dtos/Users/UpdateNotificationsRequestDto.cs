using System.ComponentModel.DataAnnotations;

namespace WebApiP33.Dtos.Users;

public sealed class UpdateNotificationsRequestDto
{
    [Required]
    public NotificationSettingsDto Notifications { get; set; } = new();
}
