using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Messages;
using WebApiP33.Dtos.Users;
using WebApiP33.Hubs;
using WebApiP33.Infrastructure;
using WebApiP33.Models;
using WebApiP33.Services;

namespace WebApiP33.Controllers;

[Authorize]
[ApiController]
[Route("api/messages")]
public sealed class MessagesController : ControllerBase
{
    private readonly MongoContext _mongoContext;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly UserMapper _userMapper;
    private readonly ChatProjectionService _chatProjectionService;
    private readonly ChannelProjectionService _channelProjectionService;

    public MessagesController(
        MongoContext mongoContext,
        IHubContext<ChatHub> hubContext,
        UserMapper userMapper,
        ChatProjectionService chatProjectionService,
        ChannelProjectionService channelProjectionService)
    {
        _mongoContext = mongoContext;
        _hubContext = hubContext;
        _userMapper = userMapper;
        _chatProjectionService = chatProjectionService;
        _channelProjectionService = channelProjectionService;
    }

    [HttpPatch("{id}")]
    public async Task<ActionResult<MessageDto>> Edit([FromRoute] string id, [FromBody] EditMessageRequestDto request)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var newText = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(newText))
        {
            return BadRequest(new { message = "Message text cannot be empty." });
        }

        var chatMessage = await _mongoContext.Messages.Find(m => m.Id == id).FirstOrDefaultAsync();
        if (chatMessage is not null)
        {
            return await EditChatMessage(chatMessage, currentUserId, newText);
        }

        var channelMessage = await _mongoContext.ChannelMessages.Find(m => m.Id == id).FirstOrDefaultAsync();
        if (channelMessage is not null)
        {
            return await EditChannelMessage(channelMessage, currentUserId, newText);
        }

        return NotFound(new { message = "Message not found." });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<object>> Delete([FromRoute] string id, [FromQuery] bool forAll = false)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var chatMessage = await _mongoContext.Messages.Find(m => m.Id == id).FirstOrDefaultAsync();
        if (chatMessage is not null)
        {
            return await DeleteChatMessage(chatMessage, currentUserId, forAll);
        }

        var channelMessage = await _mongoContext.ChannelMessages.Find(m => m.Id == id).FirstOrDefaultAsync();
        if (channelMessage is not null)
        {
            return await DeleteChannelMessage(channelMessage, currentUserId, forAll);
        }

        return NotFound(new { message = "Message not found." });
    }

    private async Task<ActionResult<MessageDto>> EditChatMessage(Message message, string currentUserId, string text)
    {
        var chat = await _mongoContext.Chats
            .Find(c => c.Id == message.ChatId && c.ParticipantIds.Contains(currentUserId))
            .FirstOrDefaultAsync();
        if (chat is null)
        {
            return Forbid();
        }

        if (message.SenderId != currentUserId)
        {
            return Forbid();
        }

        if (message.IsDeleted)
        {
            return BadRequest(new { message = "Deleted message cannot be edited." });
        }

        message.Text = text;
        message.IsEdited = true;
        message.EditedAt = DateTime.UtcNow;
        await _mongoContext.Messages.ReplaceOneAsync(m => m.Id == message.Id, message);

        await RecalculateChatLastMessage(chat);
        await BroadcastChatUpdated(chat);

        var dto = await BuildChatMessageDto(message);
        await _hubContext.Clients.Group(HubGroups.Chat(chat.Id)).SendAsync("MessageEdited", dto);
        return Ok(dto);
    }

    private async Task<ActionResult<MessageDto>> EditChannelMessage(ChannelMessage message, string currentUserId, string text)
    {
        var membership = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == message.ChannelId && m.UserId == currentUserId)
            .FirstOrDefaultAsync();
        if (membership is null)
        {
            return Forbid();
        }

        if (message.AuthorId != currentUserId)
        {
            return Forbid();
        }

        if (message.IsDeleted)
        {
            return BadRequest(new { message = "Deleted message cannot be edited." });
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == message.ChannelId).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        message.Text = text;
        message.EditedAt = DateTime.UtcNow;
        await _mongoContext.ChannelMessages.ReplaceOneAsync(m => m.Id == message.Id, message);

        await RecalculateChannelLastMessage(channel);
        await BroadcastChannelUpdated(channel);

        var dto = await BuildChannelMessageDto(message);
        await _hubContext.Clients.Group(HubGroups.Channel(channel.Id)).SendAsync("MessageEdited", dto);
        return Ok(dto);
    }

    private async Task<ActionResult<object>> DeleteChatMessage(Message message, string currentUserId, bool forAll)
    {
        var chat = await _mongoContext.Chats
            .Find(c => c.Id == message.ChatId && c.ParticipantIds.Contains(currentUserId))
            .FirstOrDefaultAsync();
        if (chat is null)
        {
            return Forbid();
        }

        if (!forAll)
        {
            if (!message.DeletedForUserIds.Contains(currentUserId))
            {
                message.DeletedForUserIds.Add(currentUserId);
                await _mongoContext.Messages.ReplaceOneAsync(m => m.Id == message.Id, message);
            }

            return Ok(new
            {
                id = message.Id,
                scope = "chat",
                forAll = false
            });
        }

        var isAdmin = chat.AdminIds.Contains(currentUserId);
        if (message.SenderId != currentUserId && !isAdmin)
        {
            return Forbid();
        }

        if (!message.IsDeleted)
        {
            message.IsDeleted = true;
            message.DeletedAt = DateTime.UtcNow;
            message.DeletedByUserId = currentUserId;
            message.DeletedByAdmin = message.SenderId != currentUserId;
            message.IsEdited = false;
            message.EditedAt = null;
            await _mongoContext.Messages.ReplaceOneAsync(m => m.Id == message.Id, message);
        }

        await RecalculateChatLastMessage(chat);
        await BroadcastChatUpdated(chat);

        var dto = await BuildChatMessageDto(message);
        await _hubContext.Clients.Group(HubGroups.Chat(chat.Id)).SendAsync("MessageDeleted", dto);
        return Ok(dto);
    }

    private async Task<ActionResult<object>> DeleteChannelMessage(ChannelMessage message, string currentUserId, bool forAll)
    {
        var membership = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == message.ChannelId && m.UserId == currentUserId)
            .FirstOrDefaultAsync();
        if (membership is null)
        {
            return Forbid();
        }

        var channel = await _mongoContext.Channels.Find(c => c.Id == message.ChannelId).FirstOrDefaultAsync();
        if (channel is null)
        {
            return NotFound(new { message = "Channel not found." });
        }

        if (!forAll)
        {
            if (!message.DeletedForUserIds.Contains(currentUserId))
            {
                message.DeletedForUserIds.Add(currentUserId);
                await _mongoContext.ChannelMessages.ReplaceOneAsync(m => m.Id == message.Id, message);
            }

            return Ok(new
            {
                id = message.Id,
                scope = "channel",
                forAll = false
            });
        }

        var isModerator = membership.Role is "owner" or "admin";
        if (message.AuthorId != currentUserId && !isModerator)
        {
            return Forbid();
        }

        if (!message.IsDeleted)
        {
            message.IsDeleted = true;
            message.DeletedAt = DateTime.UtcNow;
            message.DeletedByUserId = currentUserId;
            message.DeletedByAdmin = message.AuthorId != currentUserId;
            message.EditedAt = null;
            await _mongoContext.ChannelMessages.ReplaceOneAsync(m => m.Id == message.Id, message);
        }

        await RecalculateChannelLastMessage(channel);
        await BroadcastChannelUpdated(channel);

        var dto = await BuildChannelMessageDto(message);
        await _hubContext.Clients.Group(HubGroups.Channel(channel.Id)).SendAsync("MessageDeleted", dto);
        return Ok(dto);
    }

    private async Task RecalculateChatLastMessage(Chat chat)
    {
        var latest = await _mongoContext.Messages
            .Find(m => m.ChatId == chat.Id)
            .SortByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync();

        if (latest is null)
        {
            chat.LastMessageText = null;
            chat.LastMessageAt = null;
            chat.LastMessageSenderId = null;
            chat.LastMessageSenderNickname = null;
        }
        else
        {
            chat.LastMessageText = latest.IsDeleted
                ? (latest.DeletedByAdmin ? "Сообщение удалено администратором" : "Сообщение удалено")
                : latest.Text;
            chat.LastMessageAt = latest.CreatedAt;
            chat.LastMessageSenderId = latest.SenderId;

            var sender = await _mongoContext.Users.Find(u => u.Id == latest.SenderId).FirstOrDefaultAsync();
            chat.LastMessageSenderNickname = sender?.Nickname ?? "User";
        }

        chat.UpdatedAt = DateTime.UtcNow;
        await _mongoContext.Chats.ReplaceOneAsync(c => c.Id == chat.Id, chat);
    }

    private async Task RecalculateChannelLastMessage(Channel channel)
    {
        var latest = await _mongoContext.ChannelMessages
            .Find(m => m.ChannelId == channel.Id)
            .SortByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync();

        if (latest is null)
        {
            channel.LastMessageText = null;
            channel.LastMessageAt = null;
            channel.LastMessageAuthorId = null;
            channel.LastMessageAuthorName = null;
        }
        else
        {
            channel.LastMessageText = latest.IsDeleted
                ? (latest.DeletedByAdmin ? "Сообщение удалено администратором" : "Сообщение удалено")
                : (string.IsNullOrWhiteSpace(latest.Text) ? "[Attachment]" : latest.Text);
            channel.LastMessageAt = latest.CreatedAt;
            channel.LastMessageAuthorId = latest.AuthorId;

            var sender = await _mongoContext.Users.Find(u => u.Id == latest.AuthorId).FirstOrDefaultAsync();
            channel.LastMessageAuthorName = sender?.Nickname ?? "User";
        }

        channel.UpdatedAt = DateTime.UtcNow;
        await _mongoContext.Channels.ReplaceOneAsync(c => c.Id == channel.Id, channel);
    }

    private async Task<MessageDto> BuildChatMessageDto(Message message)
    {
        var sender = await _mongoContext.Users.Find(u => u.Id == message.SenderId).FirstOrDefaultAsync();
        var summary = sender is null
            ? new UserSummaryDto { Id = message.SenderId, Nickname = "Deleted user" }
            : _userMapper.ToSummary(sender);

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
            Sender = summary
        };
    }

    private async Task<MessageDto> BuildChannelMessageDto(ChannelMessage message)
    {
        var sender = await _mongoContext.Users.Find(u => u.Id == message.AuthorId).FirstOrDefaultAsync();
        var summary = sender is null
            ? new UserSummaryDto { Id = message.AuthorId, Nickname = "Deleted user" }
            : _userMapper.ToSummary(sender);
        var dto = _channelProjectionService.ToChannelMessageDto(message, summary);
        if (dto.IsDeleted)
        {
            dto.Text = dto.DeletedByAdmin ? "Сообщение удалено администратором" : "Сообщение удалено";
            dto.Attachments = [];
        }

        return dto;
    }

    private async Task BroadcastChatUpdated(Chat chat)
    {
        chat.ParticipantIds ??= [];
        if (chat.ParticipantIds.Count == 0)
        {
            return;
        }

        var allUsers = await _mongoContext.Users
            .Find(u => chat.ParticipantIds.Contains(u.Id))
            .ToListAsync();
        var userMap = allUsers.ToDictionary(u => u.Id, u => u);

        foreach (var participantId in chat.ParticipantIds)
        {
            var item = _chatProjectionService.BuildChatItem(chat, userMap, participantId);
            await _hubContext.Clients.Group(HubGroups.User(participantId)).SendAsync("ChatUpdated", item);
        }
    }

    private async Task BroadcastChannelUpdated(Channel channel)
    {
        var memberRows = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .ToListAsync();
        var memberIds = memberRows.Select(m => m.UserId).Distinct().ToList();
        if (memberIds.Count == 0)
        {
            return;
        }

        foreach (var member in memberRows)
        {
            var item = _channelProjectionService.BuildChannelListItem(channel, memberRows.Count, member);
            await _hubContext.Clients.Group(HubGroups.User(member.UserId)).SendAsync("ChannelUpdated", item);
            await _hubContext.Clients.Group(HubGroups.User(member.UserId)).SendAsync("ChatUpdated", _channelProjectionService.ToChatListItem(item));
        }
    }
}
