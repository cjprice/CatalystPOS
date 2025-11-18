namespace CatalystPOS.Data;

public sealed class MessageReadReceipt
{
    public long Id { get; set; }
    public long MessageId { get; set; }
    public Message? Message { get; set; }
    public long EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTimeOffset ReadAt { get; set; } = DateTimeOffset.UtcNow;
}

