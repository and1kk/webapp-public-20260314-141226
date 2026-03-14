using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class PrivacySettings
{
    [BsonElement("lastSeenVisibility")]
    public string LastSeenVisibility { get; set; } = "everyone";

    [BsonElement("whoCanMessage")]
    public string WhoCanMessage { get; set; } = "everyone";

    [BsonElement("profileVisibility")]
    public string ProfileVisibility { get; set; } = "everyone";

    public static PrivacySettings CreateDefault()
    {
        return new PrivacySettings();
    }
}
