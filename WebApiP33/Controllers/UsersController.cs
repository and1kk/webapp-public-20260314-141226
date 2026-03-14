using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Users;
using WebApiP33.Infrastructure;
using WebApiP33.Models;
using WebApiP33.Services;

namespace WebApiP33.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private static readonly Regex ColorRegex = new("^#([0-9a-fA-F]{6})$", RegexOptions.Compiled);

    private readonly MongoContext _mongoContext;
    private readonly PresenceTracker _presenceTracker;
    private readonly UserMapper _userMapper;

    public UsersController(MongoContext mongoContext, PresenceTracker presenceTracker, UserMapper userMapper)
    {
        _mongoContext = mongoContext;
        _presenceTracker = presenceTracker;
        _userMapper = userMapper;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserSummaryDto>>> Search([FromQuery] string? query)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var filter = Builders<User>.Filter.Ne(u => u.Id, currentUserId);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = Regex.Escape(query.Trim());
            var regex = new BsonRegularExpression(term, "i");
            var queryFilter =
                Builders<User>.Filter.Regex(u => u.Username, regex) |
                Builders<User>.Filter.Regex(u => u.Nickname, regex) |
                Builders<User>.Filter.Regex(u => u.Email, regex);
            filter &= queryFilter;
        }

        var users = await _mongoContext.Users
            .Find(filter)
            .SortBy(u => u.Nickname)
            .Limit(25)
            .ToListAsync();

        return Ok(users.Select(_userMapper.ToSummary).ToList());
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var user = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [HttpPatch("me/profile")]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateProfileRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var conflictExists = await _mongoContext.Users
            .Find(u =>
                u.Id != currentUserId &&
                (u.UsernameNormalized == normalizedUsername || u.EmailNormalized == normalizedEmail))
            .AnyAsync();

        if (conflictExists)
        {
            return Conflict(new { message = "Username or email is already used by another account." });
        }

        var avatar = request.Avatar.Trim();
        if (string.IsNullOrWhiteSpace(avatar))
        {
            avatar = BuildAvatarUrl(request.Nickname.Trim());
        }

        var update = Builders<User>.Update
            .Set(u => u.Username, request.Username.Trim())
            .Set(u => u.UsernameNormalized, normalizedUsername)
            .Set(u => u.Nickname, request.Nickname.Trim())
            .Set(u => u.Email, request.Email.Trim())
            .Set(u => u.EmailNormalized, normalizedEmail)
            .Set(u => u.Bio, request.Bio.Trim())
            .Set(u => u.Avatar, avatar);

        await _mongoContext.Users.UpdateOneAsync(u => u.Id == currentUserId, update);

        var user = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [HttpPatch("me/appearance")]
    public async Task<ActionResult<UserProfileDto>> UpdateAppearance([FromBody] UpdateAppearanceRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var incoming = request.Appearance;
        if (!ValidateAppearance(incoming, out var validationError))
        {
            return BadRequest(new { message = validationError });
        }

        var sanitizedTheme = request.Theme.Trim().ToLowerInvariant();
        var appearance = new AppearanceSettings
        {
            Mode = sanitizedTheme,
            PrimaryColor = incoming.PrimaryColor,
            AccentColor = incoming.AccentColor,
            BackgroundColor = incoming.BackgroundColor,
            SidebarColor = incoming.SidebarColor,
            ChatBackground = incoming.ChatBackground,
            OutgoingBubbleColor = incoming.OutgoingBubbleColor,
            IncomingBubbleColor = incoming.IncomingBubbleColor,
            TextColor = incoming.TextColor,
            MutedTextColor = incoming.MutedTextColor,
            FontScale = incoming.FontScale,
            Radius = incoming.Radius
        };

        var update = Builders<User>.Update
            .Set(u => u.Theme, sanitizedTheme)
            .Set(u => u.AccentColor, incoming.AccentColor)
            .Set(u => u.Appearance, appearance);

        await _mongoContext.Users.UpdateOneAsync(u => u.Id == currentUserId, update);

        var user = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [HttpPatch("me/notifications")]
    public async Task<ActionResult<UserProfileDto>> UpdateNotifications([FromBody] UpdateNotificationsRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var notifications = new NotificationSettings
        {
            SoundEnabled = request.Notifications.SoundEnabled,
            MuteChats = request.Notifications.MuteChats
        };

        await _mongoContext.Users.UpdateOneAsync(
            u => u.Id == currentUserId,
            Builders<User>.Update.Set(u => u.Notifications, notifications));

        var user = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [HttpPatch("me/privacy")]
    public async Task<ActionResult<UserProfileDto>> UpdatePrivacy([FromBody] UpdatePrivacyRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var lastSeenVisibility = request.Privacy.LastSeenVisibility.Trim().ToLowerInvariant();
        var whoCanMessage = request.Privacy.WhoCanMessage.Trim().ToLowerInvariant();
        var profileVisibility = request.Privacy.ProfileVisibility.Trim().ToLowerInvariant();

        if (!IsOneOf(lastSeenVisibility, "everyone", "contacts", "nobody") ||
            !IsOneOf(whoCanMessage, "everyone", "contacts") ||
            !IsOneOf(profileVisibility, "everyone", "contacts", "nobody"))
        {
            return BadRequest(new { message = "Invalid privacy values." });
        }

        var privacy = new PrivacySettings
        {
            LastSeenVisibility = lastSeenVisibility,
            WhoCanMessage = whoCanMessage,
            ProfileVisibility = profileVisibility
        };

        await _mongoContext.Users.UpdateOneAsync(
            u => u.Id == currentUserId,
            Builders<User>.Update.Set(u => u.Privacy, privacy));

        var user = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(_userMapper.ToProfile(user));
    }

    [HttpGet("online")]
    public ActionResult<IReadOnlyCollection<string>> OnlineUsers()
    {
        return Ok(_presenceTracker.GetOnlineUserIds());
    }

    [HttpPatch("theme")]
    public async Task<ActionResult<UserProfileDto>> UpdateTheme([FromBody] UpdateThemeRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var theme = request.Theme.Trim().ToLowerInvariant();
        if (theme is not ("light" or "dark" or "custom"))
        {
            return BadRequest(new { message = "Theme must be light, dark or custom." });
        }

        await _mongoContext.Users.UpdateOneAsync(
            u => u.Id == currentUserId,
            Builders<User>.Update.Set(u => u.Theme, theme));

        var updatedUser = await _mongoContext.Users
            .Find(u => u.Id == currentUserId)
            .FirstOrDefaultAsync();

        if (updatedUser is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(_userMapper.ToProfile(updatedUser));
    }

    private static bool ValidateAppearance(AppearanceSettingsDto settings, out string? message)
    {
        var validColors = ColorRegex.IsMatch(settings.PrimaryColor) &&
                          ColorRegex.IsMatch(settings.AccentColor) &&
                          ColorRegex.IsMatch(settings.BackgroundColor) &&
                          ColorRegex.IsMatch(settings.SidebarColor) &&
                          ColorRegex.IsMatch(settings.ChatBackground) &&
                          ColorRegex.IsMatch(settings.OutgoingBubbleColor) &&
                          ColorRegex.IsMatch(settings.IncomingBubbleColor) &&
                          ColorRegex.IsMatch(settings.TextColor) &&
                          ColorRegex.IsMatch(settings.MutedTextColor);
        if (!validColors)
        {
            message = "Color fields must be hex values like #2AABEE.";
            return false;
        }

        if (settings.FontScale is < 0.85 or > 1.35)
        {
            message = "Font scale must be between 0.85 and 1.35.";
            return false;
        }

        if (settings.Radius is < 6 or > 28)
        {
            message = "Radius must be between 6 and 28.";
            return false;
        }

        message = null;
        return true;
    }

    private static bool IsOneOf(string value, params string[] allowed)
    {
        return allowed.Contains(value);
    }

    private static string BuildAvatarUrl(string nickname)
    {
        return $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(nickname)}&background=2AABEE&color=fff";
    }
}
