using System.ComponentModel.DataAnnotations;

namespace CatalystPOS.Data;

public sealed class Message
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
    public long SenderId { get; set; }
    public Employee? Sender { get; set; }
    [MaxLength(4000)] public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EditedAt { get; set; }
    public bool IsDeleted { get; set; }

    public List<MessageAttachment> Attachments { get; set; } = new();
    public List<MessageReadReceipt> ReadReceipts { get; set; } = new();
}

