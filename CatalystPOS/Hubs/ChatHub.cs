using Microsoft.AspNetCore.SignalR;
using CatalystPOS.Data;
using CatalystPOS.Services;
using System.Security.Claims;

namespace CatalystPOS.Hubs;

public class ChatHub : Hub
{
    private readonly ChatService _chatService;
    private readonly NotificationService _notificationService;
    private readonly AppDbContext _db;
    private static readonly Dictionary<string, long> _connectionToEmployee = new Dictionary<string, long>();
    private static readonly Dictionary<long, HashSet<string>> _employeeToConnections = new Dictionary<long, HashSet<string>>();

    public ChatHub(ChatService chatService, NotificationService notificationService, AppDbContext db)
    {
        _chatService = chatService;
        _notificationService = notificationService;
        _db = db;
    }

    public override async Task OnConnectedAsync()
    {
        try
        {
            await base.OnConnectedAsync();
            
            var employeeId = GetEmployeeIdFromContext();
            
            if (employeeId.HasValue)
            {
                lock (_connectionToEmployee)
                {
                    _connectionToEmployee[Context.ConnectionId] = employeeId.Value;
                    if (!_employeeToConnections.ContainsKey(employeeId.Value))
                    {
                        _employeeToConnections[employeeId.Value] = new HashSet<string>();
                    }
                    _employeeToConnections[employeeId.Value].Add(Context.ConnectionId);
                }
                
                // Notify all clients that this user is now online
                await Clients.All.SendAsync("UserOnline", employeeId.Value);
            }
        }
        catch (Exception)
        {
            // Silently handle connection errors
        }
    }
    
    public async Task RegisterEmployee(long employeeId)
    {
        try
        {
            lock (_connectionToEmployee)
            {
                _connectionToEmployee[Context.ConnectionId] = employeeId;
                if (!_employeeToConnections.ContainsKey(employeeId))
                {
                    _employeeToConnections[employeeId] = new HashSet<string>();
                }
                _employeeToConnections[employeeId].Add(Context.ConnectionId);
            }
            
            // Notify all clients that this user is now online
            await Clients.All.SendAsync("UserOnline", employeeId);
        }
        catch (Exception)
        {
            // Silently handle registration errors
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        try
        {
            long? employeeId = null;
            lock (_connectionToEmployee)
            {
                if (_connectionToEmployee.TryGetValue(Context.ConnectionId, out var empId))
                {
                    employeeId = empId;
                    _connectionToEmployee.Remove(Context.ConnectionId);
                    
                    if (_employeeToConnections.TryGetValue(empId, out var connections))
                    {
                        connections.Remove(Context.ConnectionId);
                        if (connections.Count == 0)
                        {
                            _employeeToConnections.Remove(empId);
                        }
                    }
                }
            }
            
            await base.OnDisconnectedAsync(exception);
            
            // Only notify if this was the last connection for this employee
            if (employeeId.HasValue && !_employeeToConnections.ContainsKey(employeeId.Value))
            {
                await Clients.All.SendAsync("UserOffline", employeeId.Value);
            }
        }
        catch (Exception)
        {
            // Silently handle disconnection errors
        }
    }
    
    private long? GetEmployeeIdFromContext()
    {
        if (Context.User == null)
        {
            return null;
        }
        
        if (!Context.User.Identity?.IsAuthenticated ?? true)
        {
            return null;
        }
        
        var userIdClaim = Context.User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null)
        {
            // Try alternative claim names
            userIdClaim = Context.User.FindFirst("sub") ?? Context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
        }
        
        if (userIdClaim != null && long.TryParse(userIdClaim.Value, out var employeeId))
        {
            return employeeId;
        }
        
        return null;
    }

    public async Task JoinConversation(string conversationId)
    {
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task LeaveConversation(string conversationId)
    {
        try
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
        }
        catch (Exception)
        {
            // Don't throw on leave - it's cleanup
        }
    }

    public async Task BroadcastMessage(string conversationId, string messageId)
    {
        try
        {
            var convId = long.Parse(conversationId);
            var msgId = long.Parse(messageId);

            // Get the message from database
            var message = await _chatService.GetMessageByIdAsync(msgId);
            if (message == null)
            {
                return;
            }

            // Get conversation participants
            var conversation = await _chatService.GetConversationByIdAsync(convId);
            if (conversation != null)
            {
                // Broadcast to ALL participants including the sender (so they see their own message immediately)
                await Clients.Group($"conversation_{conversationId}").SendAsync("ReceiveMessage", new
                {
                    Id = message.Id,
                    ConversationId = message.ConversationId,
                    SenderId = message.SenderId,
                    SenderName = $"{message.Sender?.FirstName} {message.Sender?.LastName}",
                    Content = message.Content,
                    CreatedAt = message.CreatedAt,
                    Attachments = (message.Attachments ?? new List<MessageAttachment>()).Select(a => new
                    {
                        a.Id,
                        a.FileName,
                        a.FilePath,
                        a.FileSize,
                        a.MimeType
                    }).ToList()
                });

                // Create notifications for participants (excluding sender)
                foreach (var participant in conversation.Participants.Where(p => p.EmployeeId != message.SenderId))
                {
                    // Create and save notification first (CreateNotificationAsync already saves)
                    await _notificationService.CreateNotificationAsync(
                        participant.EmployeeId,
                        NotificationType.ChatMessage,
                        "New Message",
                        message.Content ?? string.Empty,
                        message.Id
                    );

                    var participantIdStr = participant.EmployeeId.ToString();
                    
                    // Notify user of new notification - try multiple methods for reliability
                    try
                    {
                        await Clients.User(participantIdStr).SendAsync("NewNotification");
                    }
                    catch
                    {
                        // If User() doesn't work, fall back to broadcast
                    }
                    
                    // Broadcast to all with employee ID filtering (most reliable)
                    await Clients.All.SendAsync("NewNotificationForUser", participantIdStr);
                    
                    // Send specific chat notification event
                    await Clients.All.SendAsync("ChatNotificationUpdate", participantIdStr);
                }
            }
        }
        catch (Exception)
        {
            // Silently handle broadcast errors
        }
    }

    public async Task SendMessage(string conversationId, string senderId, string content, string? attachmentsJson = null)
    {
        try
        {
            var convId = long.Parse(conversationId);
            var sender = long.Parse(senderId);

            List<MessageAttachment>? attachments = null;
            if (!string.IsNullOrEmpty(attachmentsJson))
            {
                // Parse attachments JSON if needed
                // For now, attachments are handled server-side
            }

            var message = await _chatService.SendMessageAsync(convId, sender, content ?? string.Empty, attachments);

            // Get conversation participants
            var conversation = await _chatService.GetConversationByIdAsync(convId);
            if (conversation != null)
            {
                var participantIds = conversation.Participants
                    .Where(p => p.EmployeeId != sender)
                    .Select(p => p.EmployeeId.ToString())
                    .ToList();

                // Broadcast to ALL participants including the sender (so they see their own message immediately)
                await Clients.Group($"conversation_{conversationId}").SendAsync("ReceiveMessage", new
                {
                    Id = message.Id,
                    ConversationId = message.ConversationId,
                    SenderId = message.SenderId,
                    SenderName = $"{message.Sender?.FirstName} {message.Sender?.LastName}",
                    Content = message.Content,
                    CreatedAt = message.CreatedAt,
                    Attachments = message.Attachments.Select(a => new
                    {
                        a.Id,
                        a.FileName,
                        a.FilePath,
                        a.FileSize,
                        a.MimeType
                    })
                });

                // Create notifications for participants
                foreach (var participantId in conversation.Participants.Where(p => p.EmployeeId != sender))
                {
                    // Create and save notification first (CreateNotificationAsync already saves)
                    await _notificationService.CreateNotificationAsync(
                        participantId.EmployeeId,
                        NotificationType.ChatMessage,
                        "New Message",
                        message.Content ?? string.Empty,
                        message.Id
                    );

                    var participantIdStr = participantId.EmployeeId.ToString();
                    
                    // Notify user of new notification - try multiple methods for reliability
                    try
                    {
                        await Clients.User(participantIdStr).SendAsync("NewNotification");
                    }
                    catch
                    {
                        // If User() doesn't work, fall back to broadcast
                    }
                    
                    // Broadcast to all with employee ID filtering (most reliable)
                    await Clients.All.SendAsync("NewNotificationForUser", participantIdStr);
                    
                    // Send specific chat notification event
                    await Clients.All.SendAsync("ChatNotificationUpdate", participantIdStr);
                }
            }
        }
        catch (Exception)
        {
            throw; // Re-throw to notify client of error
        }
    }

    public async Task Typing(string conversationId, string employeeId, bool isTyping)
    {
        await Clients.GroupExcept($"conversation_{conversationId}", Context.ConnectionId)
            .SendAsync("UserTyping", employeeId, isTyping);
    }

    public async Task MessageRead(string conversationId, string messageId, string employeeId)
    {
        var convId = long.Parse(conversationId);
        var msgId = long.Parse(messageId);
        var empId = long.Parse(employeeId);

        await _chatService.MarkMessagesAsReadAsync(convId, empId);

        await Clients.Group($"conversation_{conversationId}")
            .SendAsync("MessageReadReceipt", messageId, employeeId);
    }

    public async Task NotifyBadgeUpdate(string employeeId)
    {
        // Notify user that their notification badge should update
        var employeeIdStr = employeeId;
        
        // Method 1: Group (most reliable)
        await Clients.Group($"user_{employeeIdStr}").SendAsync("NewNotification");
        
        // Method 2: User (if IUserIdProvider is working)
        try
        {
            await Clients.User(employeeIdStr).SendAsync("NewNotification");
        }
        catch (Exception)
        {
            // If User() doesn't work, fall back to broadcast
        }
        
        // Method 3: Broadcast to all with employee ID (components will filter)
        await Clients.All.SendAsync("NewNotificationForUser", employeeIdStr);
    }
    
    public async Task RequestOnlineUsers()
    {
        var onlineUserIds = new List<long>();
        lock (_employeeToConnections)
        {
            onlineUserIds = _employeeToConnections.Keys.ToList();
        }
        await Clients.Caller.SendAsync("OnlineUsersList", onlineUserIds);
    }
}

