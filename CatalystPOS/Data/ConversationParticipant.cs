namespace CatalystPOS.Data;

public sealed class ConversationParticipant
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
    public long EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastReadAt { get; set; }
}

