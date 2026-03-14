using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class AppearanceSettings
{
    [BsonElement("mode")]
    public string Mode { get; set; } = "light";

    [BsonElement("primaryColor")]
    public string PrimaryColor { get; set; } = "#2AABEE";

    [BsonElement("accentColor")]
    public string AccentColor { get; set; } = "#7C63FF";

    [BsonElement("backgroundColor")]
    public string BackgroundColor { get; set; } = "#DCE9F2";

    [BsonElement("sidebarColor")]
    public string SidebarColor { get; set; } = "#FFFFFF";

    [BsonElement("chatBackground")]
    public string ChatBackground { get; set; } = "#F4F8FC";

    [BsonElement("outgoingBubbleColor")]
    public string OutgoingBubbleColor { get; set; } = "#D5EFFF";

    [BsonElement("incomingBubbleColor")]
    public string IncomingBubbleColor { get; set; } = "#FFFFFF";

    [BsonElement("textColor")]
    public string TextColor { get; set; } = "#1F2A38";

    [BsonElement("mutedTextColor")]
    public string MutedTextColor { get; set; } = "#60758D";

    [BsonElement("fontScale")]
    public double FontScale { get; set; } = 1.0;

    [BsonElement("radius")]
    public int Radius { get; set; } = 14;

    public static AppearanceSettings CreateDefault()
    {
        return new AppearanceSettings();
    }
}
