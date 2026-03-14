using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class User
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    [BsonElement("username")]
    public string Username { get; set; } = string.Empty;

    [BsonElement("usernameNormalized")]
    public string UsernameNormalized { get; set; } = string.Empty;

    [BsonElement("nickname")]
    public string Nickname { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("emailNormalized")]
    public string EmailNormalized { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("avatar")]
    public string Avatar { get; set; } = string.Empty;

    [BsonElement("bio")]
    public string Bio { get; set; } = string.Empty;

    [BsonElement("theme")]
    public string Theme { get; set; } = "light";

    [BsonElement("accentColor")]
    public string AccentColor { get; set; } = "#2AABEE";

    [BsonElement("appearance")]
    public AppearanceSettings Appearance { get; set; } = AppearanceSettings.CreateDefault();

    [BsonElement("notifications")]
    public NotificationSettings Notifications { get; set; } = NotificationSettings.CreateDefault();

    [BsonElement("privacy")]
    public PrivacySettings Privacy { get; set; } = PrivacySettings.CreateDefault();

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("lastSeenAt")]
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
}
