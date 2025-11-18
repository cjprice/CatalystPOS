using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class NotificationService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public NotificationService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<Notification> CreateNotificationAsync(long employeeId, NotificationType type, string title, string content, long? relatedId = null)
    {
        var notification = new Notification
        {
            EmployeeId = employeeId,
            Type = type,
            Title = title,
            Content = content,
            RelatedId = relatedId,
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();
        
        InvalidateNotificationCache(notification.EmployeeId);
        return notification;
    }
    
    private void InvalidateNotificationCache(long employeeId)
    {
        _cache.Set($"notifications:version:{employeeId}", DateTimeOffset.UtcNow.Ticks);
    }

    public async Task<List<Notification>> GetUnreadNotificationsAsync(long employeeId, int limit = 50)
    {
        var versionKey = $"notifications:version:{employeeId}";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"notifications:unread:v{currentVersion}:employee:{employeeId}:limit:{limit}";
        if (_cache.TryGetValue(cacheKey, out List<Notification>? cachedNotifications))
        {
            return cachedNotifications!;
        }
        var notifications = await _db.Notifications
            .Where(n => n.EmployeeId == employeeId && !n.IsRead)
            .ToListAsync();
        
        var result = notifications
            .OrderByDescending(n => n.CreatedAt)
            .Take(limit)
            .ToList();
        
        _cache.Set(cacheKey, result, TimeSpan.FromSeconds(30));
        return result;
    }

    public async Task<List<Notification>> GetAllNotificationsAsync(long employeeId, int skip = 0, int take = 50)
    {
        var versionKey = $"notifications:version:{employeeId}";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"notifications:all:v{currentVersion}:employee:{employeeId}:skip:{skip}:take:{take}";
        if (_cache.TryGetValue(cacheKey, out List<Notification>? cachedNotifications))
        {
            return cachedNotifications!;
        }
        var notifications = await _db.Notifications
            .Where(n => n.EmployeeId == employeeId)
            .ToListAsync();
        
        var result = notifications
            .OrderByDescending(n => n.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToList();
        
        _cache.Set(cacheKey, result, TimeSpan.FromSeconds(30));
        return result;
    }

    public async Task<int> GetNotificationCountAsync(long employeeId)
    {
        var versionKey = $"notifications:version:{employeeId}";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"notifications:count:v{currentVersion}:employee:{employeeId}";
        if (_cache.TryGetValue(cacheKey, out int cachedCount))
        {
            return cachedCount;
        }
        var count = await _db.Notifications
            .CountAsync(n => n.EmployeeId == employeeId && !n.IsRead);
        
        _cache.Set(cacheKey, count, TimeSpan.FromSeconds(30));
        return count;
    }

    public async Task<int> GetChatNotificationCountAsync(long employeeId)
    {
        var versionKey = $"notifications:version:{employeeId}";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"notifications:chatcount:v{currentVersion}:employee:{employeeId}";
        if (_cache.TryGetValue(cacheKey, out int cachedCount))
        {
            return cachedCount;
        }
        var count = await _db.Notifications
            .CountAsync(n => n.EmployeeId == employeeId && 
                           n.Type == NotificationType.ChatMessage && 
                           !n.IsRead);
        
        _cache.Set(cacheKey, count, TimeSpan.FromSeconds(30));
        return count;
    }

    public async Task MarkNotificationAsReadAsync(long notificationId)
    {
        var notification = await _db.Notifications.FindAsync(notificationId);
        if (notification != null)
        {
            notification.IsRead = true;
            await _db.SaveChangesAsync();
            
            InvalidateNotificationCache(notification.EmployeeId);
        }
    }

    public async Task MarkAllNotificationsAsReadAsync(long employeeId)
    {
        var notifications = await _db.Notifications
            .Where(n => n.EmployeeId == employeeId && !n.IsRead)
            .ToListAsync();

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
        }

        await _db.SaveChangesAsync();
        
        InvalidateNotificationCache(employeeId);
    }

    public async Task MarkChatNotificationsAsReadForConversationAsync(long employeeId, long conversationId, int? cachedChatNotificationCount = null)
    {
        // Use cached count if available - if 0, skip entirely
        if (cachedChatNotificationCount.HasValue && cachedChatNotificationCount.Value == 0)
        {
            return; // No unread chat notifications, skip all database queries
        }

        // Quick check if there are any unread chat notifications
        bool hasUnreadChatNotifications;
        if (cachedChatNotificationCount.HasValue)
        {
            hasUnreadChatNotifications = cachedChatNotificationCount.Value > 0;
        }
        else
        {
            hasUnreadChatNotifications = await _db.Notifications
                .AnyAsync(n => n.EmployeeId == employeeId && 
                              n.Type == NotificationType.ChatMessage &&
                              !n.IsRead);
        }

        if (!hasUnreadChatNotifications)
        {
            return; // No unread notifications, skip
        }

        // Get all message IDs for this conversation
        var messageIds = await _db.Messages
            .Where(m => m.ConversationId == conversationId)
            .Select(m => m.Id)
            .ToListAsync();

        if (!messageIds.Any())
        {
            return;
        }

        // Use ToArray() to avoid SQLite json_each inefficiency with Contains
        var messageIdsArray = messageIds.ToArray();

        // Find notifications where RelatedId (message ID) is in the list of message IDs for this conversation
        var notifications = await _db.Notifications
            .Where(n => n.EmployeeId == employeeId && 
                       n.Type == NotificationType.ChatMessage &&
                       !n.IsRead &&
                       n.RelatedId.HasValue &&
                       messageIdsArray.Contains(n.RelatedId.Value))
            .ToListAsync();

        if (!notifications.Any())
        {
            return; // No notifications to mark as read
        }

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
        }

        await _db.SaveChangesAsync();
        
        InvalidateNotificationCache(employeeId);
    }
}

