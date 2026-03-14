namespace WebApiP33.Dtos.Common;

public sealed class AttachmentDto
{
    public string Type { get; set; } = "file";
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long Size { get; set; }
}
