using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Chats;
using WebApiP33.Dtos.Messages;
using WebApiP33.Dtos.Users;
using WebApiP33.Hubs;
using WebApiP33.Infrastructure;
using WebApiP33.Models;
using WebApiP33.Services;

namespace WebApiP33.Controllers;

[Authorize]
[ApiController]
[Route("api/chats")]
public sealed class ChatsController : ControllerBase
{
    private readonly MongoContext _mongoContext;
    private readonly ChatProjectionService _projectionService;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly UserMapper _userMapper;

    public ChatsController(
        MongoContext mongoContext,
        ChatProjectionService projectionService,
        IHubContext<ChatHub> hubContext,
        UserMapper userMapper)
    {
        _mongoContext = mongoContext;
        _projectionService = projectionService;
        _hubContext = hubContext;
        _userMapper = userMapper;
    }

    [HttpGet]
    public async Task<ActionResult<List<ChatListItemDto>>> GetChats([FromQuery] string? query, [FromQuery] bool groupsOnly = false)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var builder = Builders<Chat>.Filter;
        var filter = builder.AnyEq(c => c.ParticipantIds, currentUserId);
        if (groupsOnly)
        {
            filter &= builder.Eq(c => c.IsGroup, true);
        }

        var chats = await _mongoContext.Chats
            .Find(filter)
            .Sort(Builders<Chat>.Sort
                .Descending(c => c.LastMessageAt)
                .Descending(c => c.CreatedAt))
            .ToListAsync();

        var result = await _projectionService.BuildChatListAsync(chats, currentUserId);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLowerInvariant();
            result = result
                .Where(c =>
                    c.Title.ToLowerInvariant().Contains(term) ||
                    c.Participants.Any(p => p.Nickname.ToLowerInvariant().Contains(term)))
                .ToList();
        }

        return Ok(result);
    }

    [HttpPost("direct/{userId}")]
    public async Task<ActionResult<ChatListItemDto>> CreateOrGetDirectChat([FromRoute] string userId)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        if (currentUserId == userId)
        {
            return BadRequest(new { message = "Cannot create chat with yourself." });
        }

        var targetUserExists = await _mongoContext.Users.Find(u => u.Id == userId).AnyAsync();
        if (!targetUserExists)
        {
            return NotFound(new { message = "User not found." });
        }

        var directFilter = Builders<Chat>.Filter.Eq(c => c.IsGroup, false) &
                           Builders<Chat>.Filter.Size(c => c.ParticipantIds, 2) &
                           Builders<Chat>.Filter.All(c => c.ParticipantIds, new[] { currentUserId, userId });

        var existingChat = await _mongoContext.Chats.Find(directFilter).FirstOrDefaultAsync();
        if (existingChat is not null)
        {
            var existingDto = (await _projectionService.BuildChatListAsync([existingChat], currentUserId)).First();
            return Ok(existingDto);
        }

        var chat = new Chat
        {
            IsGroup = false,
            Title = "Direct chat",
            CreatedBy = currentUserId,
            ParticipantIds = [currentUserId, userId],
            AdminIds = [],
            UnreadCounts = new Dictionary<string, int>
            {
                [currentUserId] = 0,
                [userId] = 0
            },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _mongoContext.Chats.InsertOneAsync(chat);
        await BroadcastChatCreated(chat);

        var dto = (await _projectionService.BuildChatListAsync([chat], currentUserId)).First();
        return Ok(dto);
    }

    [HttpPost("group")]
    public async Task<ActionResult<ChatListItemDto>> CreateGroupChat([FromBody] CreateGroupChatRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var participantIds = request.ParticipantIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Append(currentUserId)
            .Distinct()
            .ToList();

        if (participantIds.Count < 3)
        {
            return BadRequest(new { message = "Group chat requires at least 3 members including you." });
        }

        var validParticipants = await _mongoContext.Users
            .Find(u => participantIds.Contains(u.Id))
            .Project(u => u.Id)
            .ToListAsync();

        if (validParticipants.Count != participantIds.Count)
        {
            return BadRequest(new { message = "Some participants were not found." });
        }

        var unread = participantIds.ToDictionary(id => id, _ => 0);
        var chat = new Chat
        {
            IsGroup = true,
            Title = request.Title.Trim(),
            Avatar = BuildGroupAvatar(request.Title),
            CreatedBy = currentUserId,
            ParticipantIds = participantIds,
            AdminIds = [currentUserId],
            UnreadCounts = unread,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _mongoContext.Chats.InsertOneAsync(chat);
        await BroadcastChatCreated(chat);

        var dto = (await _projectionService.BuildChatListAsync([chat], currentUserId)).First();
        return Ok(dto);
    }

    [HttpPost("{chatId}/participants")]
    public async Task<ActionResult<ChatListItemDto>> AddParticipants([FromRoute] string chatId, [FromBody] AddParticipantsRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var chat = await GetParticipantChat(chatId, currentUserId);
        if (chat is null)
        {
            return NotFound(new { message = "Chat not found." });
        }

        if (!chat.IsGroup)
        {
            return BadRequest(new { message = "Participants can be added only to group chats." });
        }

        if (!chat.AdminIds.Contains(currentUserId))
        {
            return Forbid();
        }

        var newParticipantIds = request.ParticipantIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct()
            .Except(chat.ParticipantIds)
            .ToList();

        if (newParticipantIds.Count == 0)
        {
            var sameDto = (await _projectionService.BuildChatListAsync([chat], currentUserId)).First();
            return Ok(sameDto);
        }

        var validUsers = await _mongoContext.Users
            .Find(u => newParticipantIds.Contains(u.Id))
            .Project(u => u.Id)
            .ToListAsync();
        if (validUsers.Count != newParticipantIds.Count)
        {
            return BadRequest(new { message = "Some participants were not found." });
        }

        foreach (var id in newParticipantIds)
        {
            chat.ParticipantIds.Add(id);
            if (!chat.UnreadCounts.ContainsKey(id))
            {
                chat.UnreadCounts[id] = 0;
            }
        }

        chat.UpdatedAt = DateTime.UtcNow;
        await _mongoContext.Chats.ReplaceOneAsync(c => c.Id == chat.Id, chat);
        await BroadcastChatUpdated(chat);

        var dto = (await _projectionService.BuildChatListAsync([chat], currentUserId)).First();
        return Ok(dto);
    }

    [HttpGet("{chatId}/messages")]
    public async Task<ActionResult<List<MessageDto>>> GetMessages([FromRoute] string chatId)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var chat = await GetParticipantChat(chatId, currentUserId);
        if (chat is null)
        {
            return NotFound(new { message = "Chat not found." });
        }

        var messages = await _mongoContext.Messages
            .Find(m => m.ChatId == chatId && !m.DeletedForUserIds.Contains(currentUserId))
            .SortBy(m => m.CreatedAt)
            .Limit(150)
            .ToListAsync();

        var senderIds = messages.Select(m => m.SenderId).Distinct().ToList();
        var users = await _mongoContext.Users.Find(u => senderIds.Contains(u.Id)).ToListAsync();
        var userMap = users.ToDictionary(u => u.Id, u => u);

        var messageDtos = messages.Select(message =>
        {
            var sender = userMap.GetValueOrDefault(message.SenderId);
            return new MessageDto
            {
                Id = message.Id,
                Scope = "chat",
                ChatId = message.ChatId,
                ChannelId = null,
                Text = message.IsDeleted
                    ? (message.DeletedByAdmin ? "Сообщение удалено администратором" : "Сообщение удалено")
                    : message.Text,
                Attachments = [],
                IsEdited = message.IsEdited,
                EditedAt = message.EditedAt,
                IsDeleted = message.IsDeleted,
                DeletedAt = message.DeletedAt,
                DeletedByAdmin = message.DeletedByAdmin,
                CreatedAt = message.CreatedAt,
                Sender = sender is null
                    ? new UserSummaryDto { Id = message.SenderId, Nickname = "Deleted user" }
                    : _userMapper.ToSummary(sender)
            };
        }).ToList();

        if (chat.UnreadCounts.TryGetValue(currentUserId, out var unread) && unread > 0)
        {
            chat.UnreadCounts[currentUserId] = 0;
            chat.UpdatedAt = DateTime.UtcNow;
            await _mongoContext.Chats.ReplaceOneAsync(c => c.Id == chat.Id, chat);
            await BroadcastChatUpdated(chat);
        }

        return Ok(messageDtos);
    }

    [HttpPost("{chatId}/messages")]
    public async Task<ActionResult<MessageDto>> SendMessage([FromRoute] string chatId, [FromBody] SendMessageRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var chat = await GetParticipantChat(chatId, currentUserId);
        if (chat is null)
        {
            return NotFound(new { message = "Chat not found." });
        }

        var text = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return BadRequest(new { message = "Message text cannot be empty." });
        }

        var sender = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (sender is null)
        {
            return Unauthorized();
        }

        var message = new Message
        {
            ChatId = chat.Id,
            SenderId = currentUserId,
            Text = text,
            IsEdited = false,
            CreatedAt = DateTime.UtcNow
        };

        await _mongoContext.Messages.InsertOneAsync(message);
        IncrementUnread(chat, currentUserId);

        chat.LastMessageText = text;
        chat.LastMessageAt = message.CreatedAt;
        chat.LastMessageSenderId = currentUserId;
        chat.LastMessageSenderNickname = sender.Nickname;
        chat.UpdatedAt = DateTime.UtcNow;

        await _mongoContext.Chats.ReplaceOneAsync(c => c.Id == chat.Id, chat);

        var messageDto = new MessageDto
        {
            Id = message.Id,
            Scope = "chat",
            ChatId = message.ChatId,
            ChannelId = null,
            Text = message.Text,
            Attachments = [],
            IsEdited = message.IsEdited,
            EditedAt = message.EditedAt,
            IsDeleted = message.IsDeleted,
            DeletedAt = message.DeletedAt,
            DeletedByAdmin = message.DeletedByAdmin,
            CreatedAt = message.CreatedAt,
            Sender = _userMapper.ToSummary(sender)
        };

        await _hubContext.Clients.Group(HubGroups.Chat(chat.Id)).SendAsync("MessageReceived", messageDto);
        await BroadcastChatUpdated(chat);

        return Ok(messageDto);
    }

    [HttpPatch("{chatId}/messages/{messageId}")]
    public async Task<ActionResult<MessageDto>> EditMessage(
        [FromRoute] string chatId,
        [FromRoute] string messageId,
        [FromBody] EditMessageRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var chat = await GetParticipantChat(chatId, currentUserId);
        if (chat is null)
        {
            return NotFound(new { message = "Chat not found." });
        }

        var message = await _mongoContext.Messages
            .Find(m => m.Id == messageId && m.ChatId == chatId)
            .FirstOrDefaultAsync();
        if (message is null)
        {
            return NotFound(new { message = "Message not found." });
        }

        if (message.SenderId != currentUserId)
        {
            return Forbid();
        }

        if (message.IsDeleted)
        {
            return BadRequest(new { message = "Deleted message cannot be edited." });
        }

        var editedText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(editedText))
        {
            return BadRequest(new { message = "Message text cannot be empty." });
        }

        message.Text = editedText;
        message.IsEdited = true;
        message.EditedAt = DateTime.UtcNow;

        await _mongoContext.Messages.ReplaceOneAsync(m => m.Id == message.Id, message);

        if (chat.LastMessageAt.HasValue && chat.LastMessageSenderId == currentUserId)
        {
            var latest = await _mongoContext.Messages
                .Find(m => m.ChatId == chat.Id)
                .SortByDescending(m => m.CreatedAt)
                .FirstOrDefaultAsync();

            if (latest is not null && latest.Id == message.Id)
            {
                chat.LastMessageText = editedText;
                chat.UpdatedAt = DateTime.UtcNow;
                await _mongoContext.Chats.ReplaceOneAsync(c => c.Id == chat.Id, chat);
                await BroadcastChatUpdated(chat);
            }
        }

        var sender = await _mongoContext.Users.Find(u => u.Id == currentUserId).FirstOrDefaultAsync();
        if (sender is null)
        {
            return Unauthorized();
        }

        var messageDto = new MessageDto
        {
            Id = message.Id,
            Scope = "chat",
            ChatId = message.ChatId,
            ChannelId = null,
            Text = message.Text,
            Attachments = [],
            IsEdited = message.IsEdited,
            EditedAt = message.EditedAt,
            IsDeleted = message.IsDeleted,
            DeletedAt = message.DeletedAt,
            DeletedByAdmin = message.DeletedByAdmin,
            CreatedAt = message.CreatedAt,
            Sender = _userMapper.ToSummary(sender)
        };

        await _hubContext.Clients.Group(HubGroups.Chat(chat.Id)).SendAsync("MessageEdited", messageDto);

        return Ok(messageDto);
    }

    private static void IncrementUnread(Chat chat, string senderId)
    {
        foreach (var participantId in chat.ParticipantIds)
        {
            if (!chat.UnreadCounts.ContainsKey(participantId))
            {
                chat.UnreadCounts[participantId] = 0;
            }

            if (participantId == senderId)
            {
                chat.UnreadCounts[participantId] = 0;
            }
            else
            {
                chat.UnreadCounts[participantId] += 1;
            }
        }
    }

    private async Task<Chat?> GetParticipantChat(string chatId, string userId)
    {
        var chat = await _mongoContext.Chats
            .Find(c => c.Id == chatId && c.ParticipantIds.Contains(userId))
            .FirstOrDefaultAsync();
        if (chat is null)
        {
            return null;
        }

        NormalizeChat(chat);
        return chat;
    }

    private static void NormalizeChat(Chat chat)
    {
        chat.ParticipantIds ??= [];
        chat.AdminIds ??= [];
        chat.UnreadCounts ??= [];
    }

    private async Task BroadcastChatCreated(Chat chat)
    {
        NormalizeChat(chat);

        var allUsers = await _mongoContext.Users
            .Find(u => chat.ParticipantIds.Contains(u.Id))
            .ToListAsync();
        var userMap = allUsers.ToDictionary(u => u.Id, u => u);

        foreach (var participantId in chat.ParticipantIds)
        {
            var item = _projectionService.BuildChatItem(chat, userMap, participantId);
            await _hubContext.Clients.Group(HubGroups.User(participantId)).SendAsync("ChatCreated", item);
        }
    }

    private async Task BroadcastChatUpdated(Chat chat)
    {
        NormalizeChat(chat);

        var allUsers = await _mongoContext.Users
            .Find(u => chat.ParticipantIds.Contains(u.Id))
            .ToListAsync();
        var userMap = allUsers.ToDictionary(u => u.Id, u => u);

        foreach (var participantId in chat.ParticipantIds)
        {
            var item = _projectionService.BuildChatItem(chat, userMap, participantId);
            await _hubContext.Clients.Group(HubGroups.User(participantId)).SendAsync("ChatUpdated", item);
        }
    }

    private static string BuildGroupAvatar(string title)
    {
        var name = string.IsNullOrWhiteSpace(title) ? "Group" : title.Trim();
        return $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(name)}&background=6A5AE0&color=fff";
    }
}
