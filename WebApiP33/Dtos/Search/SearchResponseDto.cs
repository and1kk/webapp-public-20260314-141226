using WebApiP33.Dtos.Chats;
using WebApiP33.Dtos.Channels;
using WebApiP33.Dtos.Users;

namespace WebApiP33.Dtos.Search;

public sealed class SearchResponseDto
{
    public List<UserSummaryDto> Users { get; set; } = [];
    public List<ChatListItemDto> Chats { get; set; } = [];
    public List<ChannelListItemDto> Channels { get; set; } = [];
}
