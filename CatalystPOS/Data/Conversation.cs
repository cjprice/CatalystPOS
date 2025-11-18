using System.ComponentModel.DataAnnotations;

namespace CatalystPOS.Data;

public enum ConversationType
{
    Direct,
    Group
}

public sealed class Conversation
{
    public long Id { get; set; }
    public ConversationType Type { get; set; }
    [MaxLength(200)] public string? Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<ConversationParticipant> Participants { get; set; } = new();
    public List<Message> Messages { get; set; } = new();
}

