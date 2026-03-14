using WebApiP33.Dtos.Users;
using WebApiP33.Models;

namespace WebApiP33.Services;

public sealed class UserMapper
{
    private readonly PresenceTracker _presenceTracker;

    public UserMapper(PresenceTracker presenceTracker)
    {
        _presenceTracker = presenceTracker;
    }

    public UserSummaryDto ToSummary(User user)
    {
        return new UserSummaryDto
        {
            Id = user.Id,
            Username = user.Username,
            Nickname = user.Nickname,
            Email = user.Email,
            Avatar = user.Avatar,
            Bio = user.Bio,
            Theme = user.Theme,
            AccentColor = user.AccentColor,
            CreatedAt = user.CreatedAt,
            LastSeen = user.LastSeenAt,
            IsOnline = _presenceTracker.IsOnline(user.Id)
        };
    }

    public UserProfileDto ToProfile(User user)
    {
        return new UserProfileDto
        {
            Id = user.Id,
            Username = user.Username,
            Nickname = user.Nickname,
            Email = user.Email,
            Avatar = user.Avatar,
            Bio = user.Bio,
            Theme = user.Theme,
            AccentColor = user.AccentColor,
            CreatedAt = user.CreatedAt,
            LastSeen = user.LastSeenAt,
            IsOnline = _presenceTracker.IsOnline(user.Id),
            Appearance = new AppearanceSettingsDto
            {
                Mode = user.Appearance.Mode,
                PrimaryColor = user.Appearance.PrimaryColor,
                AccentColor = user.Appearance.AccentColor,
                BackgroundColor = user.Appearance.BackgroundColor,
                SidebarColor = user.Appearance.SidebarColor,
                ChatBackground = user.Appearance.ChatBackground,
                OutgoingBubbleColor = user.Appearance.OutgoingBubbleColor,
                IncomingBubbleColor = user.Appearance.IncomingBubbleColor,
                TextColor = user.Appearance.TextColor,
                MutedTextColor = user.Appearance.MutedTextColor,
                FontScale = user.Appearance.FontScale,
                Radius = user.Appearance.Radius
            },
            Notifications = new NotificationSettingsDto
            {
                SoundEnabled = user.Notifications.SoundEnabled,
                MuteChats = user.Notifications.MuteChats
            },
            Privacy = new PrivacySettingsDto
            {
                LastSeenVisibility = user.Privacy.LastSeenVisibility,
                WhoCanMessage = user.Privacy.WhoCanMessage,
                ProfileVisibility = user.Privacy.ProfileVisibility
            }
        };
    }
}
