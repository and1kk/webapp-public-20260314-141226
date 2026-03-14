using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class Channel
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("avatar")]
    public string Avatar { get; set; } = string.Empty;

    [BsonElement("ownerId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string OwnerId { get; set; } = string.Empty;

    [BsonElement("isPrivate")]
    public bool IsPrivate { get; set; }

    [BsonElement("username")]
    public string? Username { get; set; }

    [BsonElement("usernameNormalized")]
    public string? UsernameNormalized { get; set; }

    [BsonElement("inviteCode")]
    public string InviteCode { get; set; } = string.Empty;

    [BsonElement("lastMessageText")]
    public string? LastMessageText { get; set; }

    [BsonElement("lastMessageAt")]
    public DateTime? LastMessageAt { get; set; }

    [BsonElement("lastMessageAuthorId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? LastMessageAuthorId { get; set; }

    [BsonElement("lastMessageAuthorName")]
    public string? LastMessageAuthorName { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
