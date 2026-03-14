namespace WebApiP33.Dtos.Channels;

public sealed class ChannelDetailsDto : ChannelListItemDto
{
    public string OwnerId { get; set; } = string.Empty;
    public string InviteCode { get; set; } = string.Empty;
    public List<ChannelMemberDto> Members { get; set; } = [];
}
