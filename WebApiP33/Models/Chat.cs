using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class Chat
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("avatar")]
    public string Avatar { get; set; } = string.Empty;

    [BsonElement("isGroup")]
    public bool IsGroup { get; set; }

    [BsonElement("createdBy")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string CreatedBy { get; set; } = string.Empty;

    [BsonElement("participantIds")]
    [BsonRepresentation(BsonType.ObjectId)]
    public List<string> ParticipantIds { get; set; } = [];

    [BsonElement("adminIds")]
    [BsonRepresentation(BsonType.ObjectId)]
    public List<string> AdminIds { get; set; } = [];

    [BsonElement("lastMessageText")]
    public string? LastMessageText { get; set; }

    [BsonElement("lastMessageAt")]
    public DateTime? LastMessageAt { get; set; }

    [BsonElement("lastMessageSenderId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? LastMessageSenderId { get; set; }

    [BsonElement("lastMessageSenderNickname")]
    public string? LastMessageSenderNickname { get; set; }

    [BsonElement("unreadCounts")]
    public Dictionary<string, int> UnreadCounts { get; set; } = [];

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
