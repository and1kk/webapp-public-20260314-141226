using System.ComponentModel.DataAnnotations;
using WebApiP33.Dtos.Common;

namespace WebApiP33.Dtos.Messages;

public sealed class SendMessageRequestDto
{
    [MaxLength(4000)]
    public string Text { get; set; } = string.Empty;

    public List<AttachmentDto> Attachments { get; set; } = [];
}
