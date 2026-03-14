using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class NotificationSettings
{
    [BsonElement("soundEnabled")]
    public bool SoundEnabled { get; set; } = true;

    [BsonElement("muteChats")]
    public bool MuteChats { get; set; }

    public static NotificationSettings CreateDefault()
    {
        return new NotificationSettings();
    }
}
