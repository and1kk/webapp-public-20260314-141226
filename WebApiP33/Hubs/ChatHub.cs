using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Infrastructure;
using WebApiP33.Models;
using WebApiP33.Services;

namespace WebApiP33.Hubs;

[Authorize]
public sealed class ChatHub : Hub
{
    private readonly MongoContext _mongoContext;
    private readonly PresenceTracker _presenceTracker;

    public ChatHub(MongoContext mongoContext, PresenceTracker presenceTracker)
    {
        _mongoContext = mongoContext;
        _presenceTracker = presenceTracker;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            Context.Abort();
            return;
        }

        var becameOnline = _presenceTracker.UserConnected(userId, Context.ConnectionId);

        await _mongoContext.Users.UpdateOneAsync(
            u => u.Id == userId,
            Builders<User>.Update.Set(u => u.LastSeenAt, DateTime.UtcNow));

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.User(userId));

        var userChatIds = await _mongoContext.Chats
            .Find(c => c.ParticipantIds.Contains(userId))
            .Project(c => c.Id)
            .ToListAsync();

        foreach (var chatId in userChatIds)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Chat(chatId));
        }

        var userChannelIds = await _mongoContext.ChannelMembers
            .Find(m => m.UserId == userId)
            .Project(m => m.ChannelId)
            .ToListAsync();

        foreach (var channelId in userChannelIds)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Channel(channelId));
        }

        if (becameOnline)
        {
            await Clients.All.SendAsync("OnlineUsersChanged", _presenceTracker.GetOnlineUserIds());
            await Clients.All.SendAsync("PresenceUpdated", new
            {
                userId,
                isOnline = true,
                lastSeen = DateTime.UtcNow
            });
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.GetUserId();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var wentOffline = _presenceTracker.UserDisconnected(userId, Context.ConnectionId);
            if (wentOffline)
            {
                var lastSeen = DateTime.UtcNow;
                await _mongoContext.Users.UpdateOneAsync(
                    u => u.Id == userId,
                    Builders<User>.Update.Set(u => u.LastSeenAt, lastSeen));

                await Clients.All.SendAsync("OnlineUsersChanged", _presenceTracker.GetOnlineUserIds());
                await Clients.All.SendAsync("PresenceUpdated", new
                {
                    userId,
                    isOnline = false,
                    lastSeen
                });
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinChat(string chatId)
    {
        var userId = Context.User?.GetUserId();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(chatId))
        {
            return;
        }

        var isParticipant = await _mongoContext.Chats
            .Find(c => c.Id == chatId && c.ParticipantIds.Contains(userId))
            .AnyAsync();

        if (!isParticipant)
        {
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Chat(chatId));
    }

    public async Task LeaveChat(string chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId))
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroups.Chat(chatId));
    }

    public async Task JoinChannel(string channelId)
    {
        var userId = Context.User?.GetUserId();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(channelId))
        {
            return;
        }

        var isMember = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channelId && m.UserId == userId)
            .AnyAsync();

        if (!isMember)
        {
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Channel(channelId));
    }

    public async Task LeaveChannel(string channelId)
    {
        if (string.IsNullOrWhiteSpace(channelId))
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroups.Channel(channelId));
    }

    public async Task Typing(string chatId, bool isTyping)
    {
        var userId = Context.User?.GetUserId();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(chatId))
        {
            return;
        }

        var isParticipant = await _mongoContext.Chats
            .Find(c => c.Id == chatId && c.ParticipantIds.Contains(userId))
            .AnyAsync();

        if (!isParticipant)
        {
            return;
        }

        var nickname = Context.User?.FindFirst("nickname")?.Value ?? "User";

        await Clients.GroupExcept(HubGroups.Chat(chatId), [Context.ConnectionId]).SendAsync("Typing", new
        {
            chatId,
            userId,
            nickname,
            isTyping,
            at = DateTime.UtcNow
        });
    }
}
