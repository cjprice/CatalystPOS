using System.ComponentModel.DataAnnotations;

namespace CatalystPOS.Data;

public sealed class MessageAttachment
{
    public long Id { get; set; }
    public long MessageId { get; set; }
    public Message? Message { get; set; }
    [MaxLength(255)] public string FileName { get; set; } = string.Empty;
    [MaxLength(512)] public string FilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    [MaxLength(100)] public string MimeType { get; set; } = string.Empty;
    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.UtcNow;
}

