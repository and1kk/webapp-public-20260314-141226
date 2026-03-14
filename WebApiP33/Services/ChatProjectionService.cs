using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Chats;
using WebApiP33.Models;

namespace WebApiP33.Services;

public sealed class ChatProjectionService
{
    private readonly MongoContext _mongoContext;
    private readonly PresenceTracker _presenceTracker;

    public ChatProjectionService(MongoContext mongoContext, PresenceTracker presenceTracker)
    {
        _mongoContext = mongoContext;
        _presenceTracker = presenceTracker;
    }

    public async Task<List<ChatListItemDto>> BuildChatListAsync(IEnumerable<Chat> chats, string currentUserId)
    {
        var chatList = chats.ToList();
        if (chatList.Count == 0)
        {
            return [];
        }

        var allParticipantIds = chatList
            .SelectMany(c => c.ParticipantIds)
            .Distinct()
            .ToList();

        var participants = await _mongoContext.Users
            .Find(u => allParticipantIds.Contains(u.Id))
            .ToListAsync();

        var participantMap = participants.ToDictionary(p => p.Id, p => p);

        var result = chatList
            .Select(chat => BuildChatItem(chat, participantMap, currentUserId))
            .OrderByDescending(c => c.LastMessageAt ?? DateTime.MinValue)
            .ThenByDescending(c => c.Id)
            .ToList();

        return result;
    }

    public ChatListItemDto BuildChatItem(
        Chat chat,
        IReadOnlyDictionary<string, User> participantMap,
        string currentUserId)
    {
        chat.ParticipantIds ??= [];
        chat.AdminIds ??= [];
        chat.UnreadCounts ??= [];

        var participantDtos = chat.ParticipantIds
            .Where(participantMap.ContainsKey)
            .Select(id =>
            {
                var u = participantMap[id];
                return new ChatParticipantDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    Nickname = u.Nickname,
                    Avatar = u.Avatar,
                    IsOnline = _presenceTracker.IsOnline(u.Id),
                    LastSeen = u.LastSeenAt,
                    IsAdmin = chat.AdminIds.Contains(u.Id)
                };
            })
            .ToList();

        var title = chat.Title;
        var avatar = chat.Avatar;
        if (!chat.IsGroup)
        {
            var peer = participantDtos.FirstOrDefault(p => p.Id != currentUserId);
            if (peer is not null)
            {
                title = peer.Nickname;
                avatar = peer.Avatar;
            }
        }

        chat.UnreadCounts.TryGetValue(currentUserId, out var unreadCount);

        return new ChatListItemDto
        {
            Id = chat.Id,
            EntityType = "chat",
            IsChannel = false,
            Title = string.IsNullOrWhiteSpace(title) ? "Untitled chat" : title,
            Avatar = avatar,
            IsGroup = chat.IsGroup,
            IsPrivate = false,
            Username = null,
            SubscriberCount = 0,
            MyRole = chat.AdminIds.Contains(currentUserId) ? "admin" : "member",
            CanPost = true,
            LastMessage = chat.LastMessageText,
            LastMessageAt = chat.LastMessageAt,
            LastMessageSenderNickname = chat.LastMessageSenderNickname,
            UnreadCount = unreadCount,
            AdminIds = chat.AdminIds,
            Participants = participantDtos
        };
    }
}
