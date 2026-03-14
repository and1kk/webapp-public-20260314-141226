using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class Message
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    [BsonElement("chatId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string ChatId { get; set; } = string.Empty;

    [BsonElement("senderId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string SenderId { get; set; } = string.Empty;

    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    [BsonElement("isEdited")]
    public bool IsEdited { get; set; }

    [BsonElement("editedAt")]
    public DateTime? EditedAt { get; set; }

    [BsonElement("isDeleted")]
    public bool IsDeleted { get; set; }

    [BsonElement("deletedAt")]
    public DateTime? DeletedAt { get; set; }

    [BsonElement("deletedByUserId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? DeletedByUserId { get; set; }

    [BsonElement("deletedByAdmin")]
    public bool DeletedByAdmin { get; set; }

    [BsonElement("deletedForUserIds")]
    [BsonRepresentation(BsonType.ObjectId)]
    public List<string> DeletedForUserIds { get; set; } = [];

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
