using MongoDB.Driver;
using WebApiP33.Data;
using WebApiP33.Dtos.Channels;
using WebApiP33.Dtos.Chats;
using WebApiP33.Dtos.Common;
using WebApiP33.Dtos.Messages;
using WebApiP33.Dtos.Users;
using WebApiP33.Models;

namespace WebApiP33.Services;

public sealed class ChannelProjectionService
{
    private readonly MongoContext _mongoContext;
    private readonly UserMapper _userMapper;

    public ChannelProjectionService(MongoContext mongoContext, UserMapper userMapper)
    {
        _mongoContext = mongoContext;
        _userMapper = userMapper;
    }

    public async Task<List<ChannelListItemDto>> BuildChannelListAsync(IEnumerable<Channel> channels, string currentUserId)
    {
        var channelList = channels.ToList();
        if (channelList.Count == 0)
        {
            return [];
        }

        var channelIds = channelList.Select(c => c.Id).ToList();
        var members = await _mongoContext.ChannelMembers
            .Find(m => channelIds.Contains(m.ChannelId))
            .ToListAsync();

        var membersByChannel = members
            .GroupBy(m => m.ChannelId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return channelList
            .Select(channel =>
            {
                var memberList = membersByChannel.GetValueOrDefault(channel.Id) ?? [];
                var me = memberList.FirstOrDefault(m => m.UserId == currentUserId);
                return BuildChannelListItem(channel, memberList.Count, me);
            })
            .OrderByDescending(c => c.LastMessageAt ?? DateTime.MinValue)
            .ThenByDescending(c => c.Id)
            .ToList();
    }

    public ChannelListItemDto BuildChannelListItem(Channel channel, int subscriberCount, ChannelMember? currentMember)
    {
        var myRole = currentMember?.Role;
        var canPost = myRole is "owner" or "admin";

        return new ChannelListItemDto
        {
            Id = channel.Id,
            Name = channel.Name,
            Description = channel.Description,
            Avatar = channel.Avatar,
            IsPrivate = channel.IsPrivate,
            Username = channel.Username,
            SubscriberCount = subscriberCount,
            IsJoined = currentMember is not null,
            MyRole = myRole,
            CanPost = canPost,
            LastMessage = channel.LastMessageText,
            LastMessageAt = channel.LastMessageAt,
            LastMessageAuthorName = channel.LastMessageAuthorName
        };
    }

    public ChatListItemDto ToChatListItem(ChannelListItemDto channelItem)
    {
        return new ChatListItemDto
        {
            Id = channelItem.Id,
            EntityType = "channel",
            IsChannel = true,
            Title = channelItem.Name,
            IsGroup = true,
            Avatar = channelItem.Avatar,
            IsPrivate = channelItem.IsPrivate,
            Username = channelItem.Username,
            SubscriberCount = channelItem.SubscriberCount,
            MyRole = channelItem.MyRole,
            CanPost = channelItem.CanPost,
            LastMessage = channelItem.LastMessage,
            LastMessageAt = channelItem.LastMessageAt,
            LastMessageSenderNickname = channelItem.LastMessageAuthorName,
            UnreadCount = 0,
            AdminIds = [],
            Participants = []
        };
    }

    public async Task<ChannelDetailsDto> BuildChannelDetailsAsync(Channel channel, string currentUserId)
    {
        var members = await _mongoContext.ChannelMembers
            .Find(m => m.ChannelId == channel.Id)
            .SortBy(m => m.JoinedAt)
            .ToListAsync();

        var userIds = members.Select(m => m.UserId).Distinct().ToList();
        var users = await _mongoContext.Users
            .Find(u => userIds.Contains(u.Id))
            .ToListAsync();
        var userMap = users.ToDictionary(u => u.Id, u => u);

        var me = members.FirstOrDefault(m => m.UserId == currentUserId);
        var memberDtos = members
            .Where(m => userMap.ContainsKey(m.UserId))
            .Select(m =>
            {
                var user = userMap[m.UserId];
                return new ChannelMemberDto
                {
                    UserId = user.Id,
                    Username = user.Username,
                    Nickname = user.Nickname,
                    Avatar = user.Avatar,
                    Role = m.Role,
                    JoinedAt = m.JoinedAt
                };
            })
            .ToList();

        var listItem = BuildChannelListItem(channel, members.Count, me);

        return new ChannelDetailsDto
        {
            Id = listItem.Id,
            Name = listItem.Name,
            Description = listItem.Description,
            Avatar = listItem.Avatar,
            IsPrivate = listItem.IsPrivate,
            Username = listItem.Username,
            SubscriberCount = listItem.SubscriberCount,
            IsJoined = listItem.IsJoined,
            MyRole = listItem.MyRole,
            CanPost = listItem.CanPost,
            LastMessage = listItem.LastMessage,
            LastMessageAt = listItem.LastMessageAt,
            LastMessageAuthorName = listItem.LastMessageAuthorName,
            OwnerId = channel.OwnerId,
            InviteCode = listItem.MyRole is "owner" or "admin" ? channel.InviteCode : string.Empty,
            Members = memberDtos
        };
    }

    public MessageDto ToChannelMessageDto(ChannelMessage message, UserSummaryDto sender)
    {
        return new MessageDto
        {
            Id = message.Id,
            Scope = "channel",
            ChannelId = message.ChannelId,
            Text = message.Text,
            Attachments = message.Attachments.Select(ToAttachmentDto).ToList(),
            IsEdited = message.EditedAt.HasValue,
            EditedAt = message.EditedAt,
            IsDeleted = message.IsDeleted,
            DeletedAt = message.DeletedAt,
            DeletedByAdmin = message.DeletedByAdmin,
            CreatedAt = message.CreatedAt,
            Sender = sender
        };
    }

    public static AttachmentDto ToAttachmentDto(AttachmentItem attachment)
    {
        return new AttachmentDto
        {
            Type = attachment.Type,
            Url = attachment.Url,
            FileName = attachment.FileName,
            MimeType = attachment.MimeType,
            Size = attachment.Size
        };
    }

    public static AttachmentItem ToAttachment(AttachmentDto attachment)
    {
        return new AttachmentItem
        {
            Type = attachment.Type.Trim().ToLowerInvariant(),
            Url = attachment.Url.Trim(),
            FileName = attachment.FileName.Trim(),
            MimeType = attachment.MimeType.Trim(),
            Size = Math.Max(attachment.Size, 0)
        };
    }
}
