using MongoDB.Bson.Serialization.Attributes;

namespace WebApiP33.Models;

public sealed class AttachmentItem
{
    [BsonElement("type")]
    public string Type { get; set; } = "file";

    [BsonElement("url")]
    public string Url { get; set; } = string.Empty;

    [BsonElement("fileName")]
    public string FileName { get; set; } = string.Empty;

    [BsonElement("mimeType")]
    public string MimeType { get; set; } = string.Empty;

    [BsonElement("size")]
    public long Size { get; set; }
}
