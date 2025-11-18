using System.ComponentModel.DataAnnotations;

namespace CatalystPOS.Data;

public enum NotificationType
{
    ChatMessage,
    ROAssignment,
    ROStatusChange,
    AppointmentReminder,
    Other
}

public sealed class Notification
{
    public long Id { get; set; }
    public long EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public NotificationType Type { get; set; }
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(1000)] public string Content { get; set; } = string.Empty;
    public long? RelatedId { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

