using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Bson;
using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Channels;
using WebApiP33.Dtos.Messages;
using WebApiP33.Dtos.Users;
using WebApiP33.Hubs;
using WebApiP33.Infrastructure;
using WebApiP33.Models;
using WebApiP33.Services;

namespace WebApiP33.Controllers;

[Authorize]
[ApiController]
[Route("api/channels")]
public sealed class ChannelsController : ControllerBase
{
    private static readonly Regex UsernameRegex = new("^[a-zA-Z0-9_]{4,32}$", RegexOptions.Compiled);

    private readonly MongoContext _mongoContext;
    private readonly ChannelProjectionService _projectionService;
    private readonly UserMapper _userMapper;
    private readonly IHubContext<ChatHub> _hubContext;

    public ChannelsController(
        MongoContext mongoContext,
        ChannelProjectionService projectionService,
        UserMapper userMapper,
        IHubContext<ChatHub> hubContext)
    {
        _mongoContext = mongoContext;
        _projectionService = projectionService;
        _userMapper = userMapper;
        _hubContext = hubContext;
    }

    [HttpPost]
    public async Task<ActionResult<ChannelDetailsDto>> Create([FromBody] CreateChannelRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var normalized = await ValidateChannelPayload(request.Name, request.Description, request.Avatar, request.IsPrivate, request.Username);
        if (!normalized.IsValid)
        {
            return BadRequest(new { message = normalized.Error });
        }

        var channel = new Channel
        {
            Name = normalized.Name,
            Description = normalized.Description,
            Avatar = normalized.Avatar,
            OwnerId = currentUserId,
            IsPrivate = request.IsPrivate,
            Username = normalized.Username,
            UsernameNormalized = normalized.UsernameNormalized,
            InviteCode = GenerateInviteCode(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _mongoContext.Channels.InsertOneAsync(channel);
        await _mongoContext.ChannelMembers.InsertOneAsync(new ChannelMember
        {
            ChannelId = channel.Id,
            UserId = currentUserId,
            Role = "owner",
            JoinedAt = DateTime.UtcNow
        });

        var details = await _projectionService.BuildChannelDetailsAsync(channel, currentUserId);
        await BroadcastChannelSnapshot(channel, [currentUserId], created: true);
        return Ok(details);
    }

    [HttpGet]
    public async Task<ActionResult<List<ChannelListItemDto>>> GetList([FromQuery] string? query, [FromQuery] bool includePublic = true)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var myMemberships = await _mongoContext.ChannelMembers
            .Find(m => m.UserId == currentUserId)
            .ToListAsync();

        var myChannelIds = myMemberships.Select(m => m.ChannelId).ToList();

        var filter = includePublic
            ? Builders<Channel>.Filter.In(c => c.Id, myChannelIds) | Builders<Channel>.Filter.Eq(c => c.IsPrivate, false)
            : Builders<Channel>.Filter.In(c => c.Id, myChannelIds);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = new BsonRegularExpression(Regex.Escape(query.Trim()), "i");
            var searchFilter =
                Builders<Channel>.Filter.Regex(c => c.Name, pattern) |
                Builders<Channel>.Filter.Regex(c => c.Description, pattern) |
                Builders<Channel>.Filter.Regex(c => c.Username, pattern);
            filter &= searchFilter;
        }

        var channels = await _mongoContext.Channels
            .Find(filter)
            .Sort(Builders<Channel>.Sort.Descending(c => c.LastMessageAt).Descending(c => c.CreatedAt))
            .Limit(80)
            .ToListAsync();

        var result = await _projectionService.BuildChannelListAsync(channels, currentUserId);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ChannelDetailsDto>> Get([FromRoute] string id)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        var member = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id && m.UserId == currentUserId)
            .FirstOrDefaultAsync();

        if (channel.IsPrivate && member is null)
        {
            return Forbid();
        }

        var details = await _projectionService.BuildChannelDetailsAsync(channel, currentUserId);
        return Ok(details);
    }

    [HttpPatch("{id}")]
    public async Task<ActionResult<ChannelDetailsDto>> Update([FromRoute] string id, [FromBody] UpdateChannelRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        if (channel.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var normalized = await ValidateChannelPayload(request.Name, request.Description, request.Avatar, request.IsPrivate, request.Username, channel.Id);
        if (!normalized.IsValid)
        {
            return BadRequest(new { message = normalized.Error });
        }

        channel.Name = normalized.Name;
        channel.Description = normalized.Description;
        channel.Avatar = normalized.Avatar;
        channel.IsPrivate = request.IsPrivate;
        channel.Username = normalized.Username;
        channel.UsernameNormalized = normalized.UsernameNormalized;
        channel.UpdatedAt = DateTime.UtcNow;

        await _mongoContext.Channels.ReplaceOneAsync(c => c.Id == channel.Id, channel);

        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .Project(m => m.UserId)
            .ToListAsync();
        await BroadcastChannelSnapshot(channel, memberIds, created: false);

        var details = await _projectionService.BuildChannelDetailsAsync(channel, currentUserId);
        return Ok(details);
    }

    [HttpPost("{id}/join")]
    public async Task<ActionResult<ChannelDetailsDto>> Join([FromRoute] string id, [FromBody] JoinChannelRequestDto? request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        var existing = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == id && m.UserId == currentUserId)
            .FirstOrDefaultAsync();
        if (existing is not null)
        {
            var detailsExists = await _projectionService.BuildChannelDetailsAsync(channel, currentUserId);
            return Ok(detailsExists);
        }

        if (channel.IsPrivate && !string.Equals(channel.InviteCode, request?.InviteCode?.Trim(), StringComparison.Ordinal))
        {
            return BadRequest(new { message = "Invalid invite code." });
        }

        await _mongoContext.ChannelMembers.InsertOneAsync(new ChannelMember
        {
            ChannelId = channel.Id,
            UserId = currentUserId,
            Role = "subscriber",
            JoinedAt = DateTime.UtcNow
        });

        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .Project(m => m.UserId)
            .ToListAsync();

        await BroadcastChannelSnapshot(channel, memberIds, created: false);

        var details = await _projectionService.BuildChannelDetailsAsync(channel, currentUserId);
        return Ok(details);
    }

    [HttpPost("{id}/leave")]
    public async Task<ActionResult> Leave([FromRoute] string id)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        if (channel.OwnerId == currentUserId)
        {
            return BadRequest(new { message = "Channel owner cannot leave the channel." });
        }

        var deleted = await _mongoContext.ChannelMembers.DeleteOneAsync(m => m.ChannelId == id && m.UserId == currentUserId);
        if (deleted.DeletedCount == 0)
        {
            return NotFound(new { message = "Membership not found." });
        }

        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .Project(m => m.UserId)
            .ToListAsync();

        await _hubContext.Clients.Group(HubGroups.User(currentUserId)).SendAsync("ChannelRemoved", channel.Id);
        await _hubContext.Clients.Group(HubGroups.User(currentUserId)).SendAsync("ChatRemoved", new { id = channel.Id, entityType = "channel" });
        await BroadcastChannelSnapshot(channel, memberIds, created: false);

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete([FromRoute] string id)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        if (channel.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .Project(m => m.UserId)
            .ToListAsync();

        await _mongoContext.ChannelMessages.DeleteManyAsync(m => m.ChannelId == channel.Id);
        await _mongoContext.ChannelMembers.DeleteManyAsync(m => m.ChannelId == channel.Id);
        await _mongoContext.Channels.DeleteOneAsync(c => c.Id == channel.Id);

        foreach (var memberId in memberIds)
        {
            await _hubContext.Clients.Group(HubGroups.User(memberId)).SendAsync("ChannelDeleted", channel.Id);
            await _hubContext.Clients.Group(HubGroups.User(memberId)).SendAsync("ChatRemoved", new { id = channel.Id, entityType = "channel" });
        }

        return NoContent();
    }

    [HttpPost("{id}/admins")]
    public async Task<ActionResult<ChannelDetailsDto>> SetAdmin([FromRoute] string id, [FromBody] SetChannelAdminRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        if (channel.OwnerId != currentUserId)
        {
            return Forbid();
        }

        if (request.UserId == channel.OwnerId)
        {
            return BadRequest(new { message = "Owner role cannot be changed." });
        }

        var member = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == id && m.UserId == request.UserId)
            .FirstOrDefaultAsync();
        if (member is null)
        {
            return NotFound(new { message = "Member not found." });
        }

        member.Role = request.IsAdmin ? "admin" : "subscriber";
        await _mongoContext.ChannelMembers.ReplaceOneAsync(m => m.Id == member.Id, member);

        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .Project(m => m.UserId)
            .ToListAsync();
        await BroadcastChannelSnapshot(channel, memberIds, created: false);

        var details = await _projectionService.BuildChannelDetailsAsync(channel, currentUserId);
        return Ok(details);
    }

    [HttpDelete("{id}/members/{userId}")]
    public async Task<ActionResult> RemoveMember([FromRoute] string id, [FromRoute] string userId)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        var currentMember = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == id && m.UserId == currentUserId)
            .FirstOrDefaultAsync();
        if (currentMember is null)
        {
            return Forbid();
        }

        var isModerator = currentMember.Role is "owner" or "admin";
        if (!isModerator)
        {
            return Forbid();
        }

        if (userId == channel.OwnerId)
        {
            return BadRequest(new { message = "Channel owner cannot be removed." });
        }

        var targetMember = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == id && m.UserId == userId)
            .FirstOrDefaultAsync();
        if (targetMember is null)
        {
            return NotFound(new { message = "Member not found." });
        }

        if (currentMember.Role == "admin" && targetMember.Role == "admin")
        {
            return BadRequest(new { message = "Admin cannot remove another admin." });
        }

        await _mongoContext.ChannelMembers.DeleteOneAsync(m => m.Id == targetMember.Id);
        await _hubContext.Clients.Group(HubGroups.User(userId)).SendAsync("ChannelRemoved", channel.Id);
        await _hubContext.Clients.Group(HubGroups.User(userId)).SendAsync("ChatRemoved", new { id = channel.Id, entityType = "channel" });

        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .Project(m => m.UserId)
            .ToListAsync();
        await BroadcastChannelSnapshot(channel, memberIds, created: false);

        return NoContent();
    }

    [HttpGet("{id}/messages")]
    public async Task<ActionResult<List<MessageDto>>> GetMessages([FromRoute] string id)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var access = await EnsureChannelAccess(id, currentUserId, forPosting: false);
        if (!access.Allowed || access.Channel is null)
        {
            return access.ErrorResult ?? Forbid();
        }

        var messages = await _mongoContext.ChannelMessages
            .Find(m => m.ChannelId == id && !m.DeletedForUserIds.Contains(currentUserId))
            .SortBy(m => m.CreatedAt)
            .Limit(200)
            .ToListAsync();

        var senderIds = messages.Select(m => m.AuthorId).Distinct().ToList();
        var users = await _mongoContext.Users.Find(u => senderIds.Contains(u.Id)).ToListAsync();
        var userMap = users.ToDictionary(u => u.Id, u => u);

        var result = messages.Select(message =>
        {
            var sender = userMap.GetValueOrDefault(message.AuthorId);
            var summary = sender is null
                ? new UserSummaryDto { Id = message.AuthorId, Nickname = "Deleted user" }
                : _userMapper.ToSummary(sender);
            var dto = _projectionService.ToChannelMessageDto(message, summary);
            if (dto.IsDeleted)
            {
                dto.Text = dto.DeletedByAdmin ? "Сообщение удалено администратором" : "Сообщение удалено";
                dto.Attachments = [];
            }

            return dto;
        }).ToList();

        return Ok(result);
    }

    [HttpPost("{id}/messages")]
    public async Task<ActionResult<MessageDto>> SendMessage([FromRoute] string id, [FromBody] SendMessageRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var access = await EnsureChannelAccess(id, currentUserId, forPosting: true);
        if (!access.Allowed || access.Channel is null)
        {
            return access.ErrorResult ?? Forbid();
        }

        var text = request.Text.Trim();
        var attachments = request.Attachments
            .Where(a => !string.IsNullOrWhiteSpace(a.Url))
            .Select(ChannelProjectionService.ToAttachment)
            .ToList();

        if (string.IsNullOrWhiteSpace(text) && attachments.Count == 0)
        {
            return BadRequest(new { message = "Message must contain text or attachment." });
        }

        var sender = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (sender is null)
        {
            return Unauthorized();
        }

        var message = new ChannelMessage
        {
            ChannelId = id,
            AuthorId = currentUserId,
            Text = text,
            Attachments = attachments,
            CreatedAt = DateTime.UtcNow
        };

        await _mongoContext.ChannelMessages.InsertOneAsync(message);

        access.Channel.LastMessageText = string.IsNullOrWhiteSpace(text) ? "[Attachment]" : text;
        access.Channel.LastMessageAt = message.CreatedAt;
        access.Channel.LastMessageAuthorId = currentUserId;
        access.Channel.LastMessageAuthorName = sender.Nickname;
        access.Channel.UpdatedAt = DateTime.UtcNow;
        await _mongoContext.Channels.ReplaceOneAsync(c => c.Id == access.Channel.Id, access.Channel);

        var dto = _projectionService.ToChannelMessageDto(message, _userMapper.ToSummary(sender));

        await _hubContext.Clients.Group(HubGroups.Channel(id)).SendAsync("MessageReceived", dto);
        var memberIds = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == id)
            .Project(m => m.UserId)
            .ToListAsync();
        await BroadcastChannelSnapshot(access.Channel, memberIds, created: false);

        return Ok(dto);
    }

    private async Task<(bool Allowed, Channel? Channel, ChannelMember? Membership, ActionResult? ErrorResult)> EnsureChannelAccess(
        string channelId,
        string currentUserId,
        bool forPosting)
    {
        var channel = await _mongoContext.Channels.Find(c => c.Id == channelId).FirstOrDefaultAsync();
        if (channel is null)
        {
            return (false, null, null, NotFound(new { message = "Channel not found." }));
        }

        var member = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channelId && m.UserId == currentUserId)
            .FirstOrDefaultAsync();

        if (channel.IsPrivate && member is null)
        {
            return (false, channel, null, Forbid());
        }

        if (forPosting)
        {
            if (member is null)
            {
                return (false, channel, null, BadRequest(new { message = "Join channel before posting." }));
            }

            if (member.Role is not ("owner" or "admin"))
            {
                return (false, channel, member, Forbid());
            }
        }

        return (true, channel, member, null);
    }

    private async Task BroadcastChannelSnapshot(Channel channel, IEnumerable<string> recipientIds, bool created)
    {
        var memberIds = recipientIds.Distinct().ToList();
        if (memberIds.Count == 0)
        {
            return;
        }

        var members = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id && memberIds.Contains(m.UserId))
            .ToListAsync();
        var roleMap = members.ToDictionary(m => m.UserId, m => m);

        var totalSubscribers = await _mongoContext.ChannelMembers
            .CountDocumentsAsync(m => m.ChannelId == channel.Id);

        foreach (var userId in memberIds)
        {
            roleMap.TryGetValue(userId, out var role);
            var channelItem = _projectionService.BuildChannelListItem(channel, (int)totalSubscribers, role);
            var chatItem = _projectionService.ToChatListItem(channelItem);

            await _hubContext.Clients.Group(HubGroups.User(userId)).SendAsync(created ? "ChannelCreated" : "ChannelUpdated", channelItem);
            await _hubContext.Clients.Group(HubGroups.User(userId)).SendAsync(created ? "ChatCreated" : "ChatUpdated", chatItem);
        }
    }

    private async Task<(bool IsValid, string Name, string Description, string Avatar, string? Username, string? UsernameNormalized, string Error)> ValidateChannelPayload(
        string name,
        string description,
        string avatar,
        bool isPrivate,
        string? username,
        string? existingChannelId = null)
    {
        var normalizedName = name.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return (false, "", "", "", null, null, "Channel name is required.");
        }

        if (normalizedName.Length < 2 || normalizedName.Length > 120)
        {
            return (false, "", "", "", null, null, "Channel name length must be between 2 and 120.");
        }

        var normalizedDescription = description.Trim();
        if (normalizedDescription.Length > 800)
        {
            return (false, "", "", "", null, null, "Description is too long.");
        }

        var normalizedAvatar = avatar.Trim();
        if (string.IsNullOrWhiteSpace(normalizedAvatar))
        {
            normalizedAvatar = BuildAvatarUrl(normalizedName);
        }

        string? channelUsername = null;
        string? channelUsernameNormalized = null;

        if (!isPrivate)
        {
            var usernameCandidate = (username ?? string.Empty).Trim().TrimStart('@');
            if (!UsernameRegex.IsMatch(usernameCandidate))
            {
                return (false, "", "", "", null, null, "Public channel username must be 4-32 chars: letters, numbers, underscore.");
            }

            channelUsername = usernameCandidate;
            channelUsernameNormalized = usernameCandidate.ToLowerInvariant();

            var usernameConflict = await _mongoContext.Channels
                .Find(c =>
                    c.UsernameNormalized == channelUsernameNormalized &&
                    (existingChannelId == null || c.Id != existingChannelId))
                .AnyAsync();
            if (usernameConflict)
            {
                return (false, "", "", "", null, null, "Channel username is already taken.");
            }
        }

        return (true, normalizedName, normalizedDescription, normalizedAvatar, channelUsername, channelUsernameNormalized, "");
    }

    private static string BuildAvatarUrl(string channelName)
    {
        return $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(channelName)}&background=2AABEE&color=fff";
    }

    private static string GenerateInviteCode()
    {
        Span<byte> bytes = stackalloc byte[9];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "").Replace("/", "").Replace("=", "");
    }
}
