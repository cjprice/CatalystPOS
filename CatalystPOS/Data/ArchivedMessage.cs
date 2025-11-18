using System.ComponentModel.DataAnnotations;

namespace CatalystPOS.Data;

public sealed class ArchivedMessage
{
    public long Id { get; set; }
    public long OriginalMessageId { get; set; }
    public long ConversationId { get; set; }
    public long SenderId { get; set; }
    [MaxLength(4000)] public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset ArchivedAt { get; set; } = DateTimeOffset.UtcNow;
}

