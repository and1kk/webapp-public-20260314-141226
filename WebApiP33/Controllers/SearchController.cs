using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;
using WebApiP33.Data;
using WebApiP33.Dtos.Search;
using WebApiP33.Infrastructure;
using WebApiP33.Services;

namespace WebApiP33.Controllers;

[Authorize]
[ApiController]
[Route("api/search")]
public sealed class SearchController : ControllerBase
{
    private readonly MongoContext _mongoContext;
    private readonly ChatProjectionService _chatProjectionService;
    private readonly ChannelProjectionService _channelProjectionService;
    private readonly UserMapper _userMapper;

    public SearchController(
        MongoContext mongoContext,
        ChatProjectionService chatProjectionService,
        ChannelProjectionService channelProjectionService,
        UserMapper userMapper)
    {
        _mongoContext = mongoContext;
        _chatProjectionService = chatProjectionService;
        _channelProjectionService = channelProjectionService;
        _userMapper = userMapper;
    }

    [HttpGet]
    public async Task<ActionResult<SearchResponseDto>> Search([FromQuery] string query)
    {
        var currentUserId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized();
        }

        var term = query.Trim();
        if (string.IsNullOrWhiteSpace(term))
        {
            return Ok(new SearchResponseDto());
        }

        var regex = new BsonRegularExpression(Regex.Escape(term), "i");
        var userFilter = Builders<Models.User>.Filter.Ne(u => u.Id, currentUserId) &
                         (
                             Builders<Models.User>.Filter.Regex(u => u.Username, regex) |
                             Builders<Models.User>.Filter.Regex(u => u.Nickname, regex) |
                             Builders<Models.User>.Filter.Regex(u => u.Email, regex)
                         );

        var users = await _mongoContext.Users
            .Find(userFilter)
            .SortBy(u => u.Nickname)
            .Limit(12)
            .ToListAsync();

        var chats = await _mongoContext.Chats
            .Find(c => c.ParticipantIds.Contains(currentUserId))
            .Limit(100)
            .ToListAsync();

        var projectedChats = await _chatProjectionService.BuildChatListAsync(chats, currentUserId);
        var filteredChats = projectedChats
            .Where(c =>
                c.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Participants.Any(p => p.Nickname.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Take(20)
            .ToList();

        var myChannelIds = await _mongoContext.ChannelMembers
            .Find(m => m.UserId == currentUserId)
            .Project(m => m.ChannelId)
            .ToListAsync();

        var channelFilter =
            (Builders<Models.Channel>.Filter.Eq(c => c.IsPrivate, false) |
             Builders<Models.Channel>.Filter.In(c => c.Id, myChannelIds)) &
            (
                Builders<Models.Channel>.Filter.Regex(c => c.Name, regex) |
                Builders<Models.Channel>.Filter.Regex(c => c.Description, regex) |
                Builders<Models.Channel>.Filter.Regex(c => c.Username, regex)
            );

        var channels = await _mongoContext.Channels
            .Find(channelFilter)
            .SortByDescending(c => c.LastMessageAt)
            .Limit(20)
            .ToListAsync();
        var projectedChannels = await _channelProjectionService.BuildChannelListAsync(channels, currentUserId);

        return Ok(new SearchResponseDto
        {
            Users = users.Select(_userMapper.ToSummary).ToList(),
            Chats = filteredChats,
            Channels = projectedChannels
        });
    }
}
