using Microsoft.Extensions.Options;
using MongoDB.Driver;
using WebApiP33.Configuration;
using WebApiP33.Models;

namespace WebApiP33.Data;

public sealed class MongoContext
{
    private readonly IMongoDatabase _database;

    public MongoContext(IOptions<MongoSettings> settings)
    {
        var mongoSettings = settings.Value;
        var client = new MongoClient(mongoSettings.ConnectionString);
        _database = client.GetDatabase(mongoSettings.DatabaseName);
    }

    public IMongoCollection<User> Users => _database.GetCollection<User>("users");
    public IMongoCollection<Chat> Chats => _database.GetCollection<Chat>("chats");
    public IMongoCollection<Message> Messages => _database.GetCollection<Message>("messages");
    public IMongoCollection<Channel> Channels => _database.GetCollection<Channel>("channels");
    public IMongoCollection<ChannelMember> ChannelMembers => _database.GetCollection<ChannelMember>("channelMembers");
    public IMongoCollection<ChannelMessage> ChannelMessages => _database.GetCollection<ChannelMessage>("channelMessages");

    public async Task EnsureIndexesAsync()
    {
        var userIndexes = new List<CreateIndexModel<User>>
        {
            new(
                Builders<User>.IndexKeys.Ascending(u => u.UsernameNormalized),
                new CreateIndexOptions { Unique = true }),
            new(
                Builders<User>.IndexKeys.Ascending(u => u.EmailNormalized),
                new CreateIndexOptions { Unique = true })
        };

        var chatIndexes = new List<CreateIndexModel<Chat>>
        {
            new(
                Builders<Chat>.IndexKeys.Ascending(c => c.ParticipantIds)),
            new(
                Builders<Chat>.IndexKeys.Ascending(c => c.AdminIds)),
            new(
                Builders<Chat>.IndexKeys.Descending(c => c.LastMessageAt))
        };

        var messageIndexes = new List<CreateIndexModel<Message>>
        {
            new(
                Builders<Message>.IndexKeys.Ascending(m => m.ChatId).Descending(m => m.CreatedAt))
        };

        var channelIndexes = new List<CreateIndexModel<Channel>>
        {
            new(
                Builders<Channel>.IndexKeys.Ascending(c => c.OwnerId)),
            new(
                Builders<Channel>.IndexKeys.Ascending(c => c.UsernameNormalized),
                new CreateIndexOptions { Unique = true, Sparse = true }),
            new(
                Builders<Channel>.IndexKeys.Descending(c => c.LastMessageAt))
        };

        var channelMemberIndexes = new List<CreateIndexModel<ChannelMember>>
        {
            new(
                Builders<ChannelMember>.IndexKeys
                    .Ascending(m => m.ChannelId)
                    .Ascending(m => m.UserId),
                new CreateIndexOptions { Unique = true }),
            new(
                Builders<ChannelMember>.IndexKeys
                    .Ascending(m => m.UserId)
                    .Descending(m => m.JoinedAt))
        };

        var channelMessageIndexes = new List<CreateIndexModel<ChannelMessage>>
        {
            new(
                Builders<ChannelMessage>.IndexKeys
                    .Ascending(m => m.ChannelId)
                    .Descending(m => m.CreatedAt))
        };

        await Users.Indexes.CreateManyAsync(userIndexes);
        await Chats.Indexes.CreateManyAsync(chatIndexes);
        await Messages.Indexes.CreateManyAsync(messageIndexes);
        await Channels.Indexes.CreateManyAsync(channelIndexes);
        await ChannelMembers.Indexes.CreateManyAsync(channelMemberIndexes);
        await ChannelMessages.Indexes.CreateManyAsync(channelMessageIndexes);
    }
}
