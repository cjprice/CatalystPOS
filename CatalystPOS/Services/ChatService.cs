using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class ChatService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public ChatService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<Conversation>> GetConversationsForEmployeeAsync(long employeeId)
    {
        var cacheKey = $"chat:conversations:employee:{employeeId}";
        if (_cache.TryGetValue(cacheKey, out List<Conversation>? cachedConversations))
        {
            return cachedConversations!;
        }

        // Get participant IDs for this employee
        var participantIds = await _db.ConversationParticipants
            .Where(p => p.EmployeeId == employeeId)
            .Select(p => p.ConversationId)
            .ToListAsync();

        if (!participantIds.Any())
        {
            var emptyList = new List<Conversation>();
            _cache.Set(cacheKey, emptyList, TimeSpan.FromMinutes(5));
            return emptyList;
        }

        // Use ToArray() to avoid SQLite json_each inefficiency with Contains
        var participantIdsArray = participantIds.ToArray();
        var conversations = await _db.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.Employee)
            .Where(c => participantIdsArray.Contains(c.Id))
            .ToListAsync();

        // Get latest message timestamp for all conversations - load in memory to avoid SQLite DateTimeOffset issues
        var conversationIds = conversations.Select(c => c.Id).ToList();
        var allMessages = await _db.Messages
            .Where(m => conversationIds.Contains(m.ConversationId) && !m.IsDeleted)
            .Select(m => new { m.ConversationId, m.CreatedAt })
            .ToListAsync();

        // Group and get max in memory
        var latestMessageDict = allMessages
            .GroupBy(m => m.ConversationId)
            .ToDictionary(g => g.Key, g => g.Max(m => m.CreatedAt));

        // Sort conversations by latest message or UpdatedAt
        var conversationsWithLatestMessage = conversations.Select(conv =>
        {
            var latestMessage = latestMessageDict.ContainsKey(conv.Id) 
                ? latestMessageDict[conv.Id] 
                : conv.UpdatedAt;
            return (conv, latestMessage);
        }).OrderByDescending(x => x.latestMessage)
          .Select(x => x.conv)
          .ToList();

        _cache.Set(cacheKey, conversationsWithLatestMessage, TimeSpan.FromMinutes(5));
        return conversationsWithLatestMessage;
    }

    public async Task<Conversation?> GetOrCreateDirectConversationAsync(long employeeId1, long employeeId2)
    {
        // Check if direct conversation already exists
        var existing = await _db.Conversations
            .Include(c => c.Participants)
            .Where(c => c.Type == ConversationType.Direct)
            .ToListAsync();

        var conversation = existing.FirstOrDefault(c =>
            c.Participants.Count == 2 &&
            c.Participants.Any(p => p.EmployeeId == employeeId1) &&
            c.Participants.Any(p => p.EmployeeId == employeeId2));

        if (conversation != null)
        {
            var result = await _db.Conversations
                .Include(c => c.Participants)
                    .ThenInclude(p => p.Employee)
                .FirstOrDefaultAsync(c => c.Id == conversation.Id);
            
            if (result != null)
            {
                _cache.Set($"chat:conversation:{result.Id}", result, TimeSpan.FromMinutes(5));
            }
            
            return result;
        }

        // Create new direct conversation
        conversation = new Conversation
        {
            Type = ConversationType.Direct,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync();

        _db.ConversationParticipants.Add(new ConversationParticipant
        {
            ConversationId = conversation.Id,
            EmployeeId = employeeId1,
            JoinedAt = DateTimeOffset.UtcNow
        });

        _db.ConversationParticipants.Add(new ConversationParticipant
        {
            ConversationId = conversation.Id,
            EmployeeId = employeeId2,
            JoinedAt = DateTimeOffset.UtcNow
        });

        await _db.SaveChangesAsync();

        var newResult = await _db.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.Employee)
            .FirstOrDefaultAsync(c => c.Id == conversation.Id);
        
        if (newResult != null)
        {
            _cache.Set($"chat:conversation:{newResult.Id}", newResult, TimeSpan.FromMinutes(5));
            InvalidateChatCacheForEmployee(new[] { employeeId1, employeeId2 }.ToList());
        }
        
        return newResult;
    }

    public async Task<Conversation> CreateGroupConversationAsync(string name, List<long> employeeIds)
    {
        var conversation = new Conversation
        {
            Type = ConversationType.Group,
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync();

        foreach (var employeeId in employeeIds)
        {
            _db.ConversationParticipants.Add(new ConversationParticipant
            {
                ConversationId = conversation.Id,
                EmployeeId = employeeId,
                JoinedAt = DateTimeOffset.UtcNow
            });
        }

        await _db.SaveChangesAsync();

        var result = await _db.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.Employee)
            .FirstOrDefaultAsync(c => c.Id == conversation.Id);
        
        if (result != null)
        {
            InvalidateChatCacheForEmployee(employeeIds);
        }
        
        return result ?? conversation;
    }
    
    private void InvalidateChatCacheForEmployee(List<long> employeeIds)
    {
        foreach (var employeeId in employeeIds)
        {
            _cache.Remove($"chat:conversations:employee:{employeeId}");
        }
    }

    public async Task<List<Message>> GetMessagesAsync(long conversationId, int skip = 0, int take = 50)
    {
        var versionKey = $"chat:messages:version:{conversationId}";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"chat:messages:v{currentVersion}:conv:{conversationId}:skip:{skip}:take:{take}";
        if (_cache.TryGetValue(cacheKey, out List<Message>? cachedMessages))
        {
            return cachedMessages!;
        }

        var messages = await _db.Messages
            .Include(m => m.Sender)
            .Include(m => m.Attachments)
            .Include(m => m.ReadReceipts)
            .AsSplitQuery()
            .Where(m => m.ConversationId == conversationId && !m.IsDeleted)
            .ToListAsync();
        
        var result = messages
            .OrderByDescending(m => m.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToList();
        
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        return result;
    }

    public async Task<Message> SendMessageAsync(long conversationId, long senderId, string content, List<MessageAttachment>? attachments = null)
    {
        var message = new Message
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.Messages.Add(message);
        await _db.SaveChangesAsync();

        if (attachments != null && attachments.Any())
        {
            foreach (var attachment in attachments)
            {
                attachment.MessageId = message.Id;
                _db.MessageAttachments.Add(attachment);
            }
            await _db.SaveChangesAsync();
        }

        var conversation = await _db.Conversations.FindAsync(conversationId);
        if (conversation != null)
        {
            conversation.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
        }

        var result = await _db.Messages
            .Include(m => m.Sender)
            .Include(m => m.Attachments)
            .FirstOrDefaultAsync(m => m.Id == message.Id);
        
        await InvalidateChatCacheForConversationAsync(conversationId);
        
        return result ?? message;
    }

    public async Task<Message?> GetMessageByIdAsync(long messageId)
    {
        return await _db.Messages
            .Include(m => m.Sender)
            .Include(m => m.Attachments)
            .FirstOrDefaultAsync(m => m.Id == messageId);
    }
    
    private async Task InvalidateChatCacheForConversationAsync(long conversationId)
    {
        _cache.Remove($"chat:conversation:{conversationId}");
        _cache.Set($"chat:messages:version:{conversationId}", DateTimeOffset.UtcNow.Ticks);
        
        // Invalidate conversations list for all participants (new messages change the list order)
        var participantIds = await _db.ConversationParticipants
            .Where(p => p.ConversationId == conversationId)
            .Select(p => p.EmployeeId)
            .ToListAsync();
        
        foreach (var employeeId in participantIds)
        {
            _cache.Remove($"chat:conversations:employee:{employeeId}");
        }
    }

    public async Task MarkMessagesAsReadAsync(long conversationId, long employeeId, Conversation? cachedConversation = null)
    {
        ConversationParticipant? participant = null;

        // Use cached conversation data if available
        if (cachedConversation != null)
        {
            participant = cachedConversation.Participants.FirstOrDefault(p => p.EmployeeId == employeeId);
            
            // If we have cached data and LastReadAt is recent, check if conversation was updated since then
            if (participant?.LastReadAt.HasValue == true)
            {
                var timeSinceLastRead = (DateTimeOffset.UtcNow - participant.LastReadAt.Value).TotalSeconds;
                
                // If LastReadAt was updated recently (within 30 seconds) and conversation hasn't been updated since, skip
                if (timeSinceLastRead < 30 && 
                    cachedConversation.UpdatedAt <= participant.LastReadAt.Value)
                {
                    return; // Already marked as read recently and no new messages, skip
                }
            }
        }

        // If not in cache, query from database
        if (participant == null)
        {
            participant = await _db.ConversationParticipants
                .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.EmployeeId == employeeId);
        }

        if (participant == null)
        {
            return;
        }

        // If LastReadAt is very recent (within 5 seconds), skip to avoid rapid-fire calls
        if (participant.LastReadAt.HasValue && 
            (DateTimeOffset.UtcNow - participant.LastReadAt.Value).TotalSeconds < 5)
        {
            return; // Just marked as read, skip
        }

        // Get all message IDs for this conversation that were sent by someone else
        var messageIds = await _db.Messages
            .Where(m => m.ConversationId == conversationId && m.SenderId != employeeId)
            .Select(m => m.Id)
            .ToListAsync();

        if (!messageIds.Any())
        {
            // Update LastReadAt even if no messages to mark
            participant.LastReadAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
            return;
        }

        // Get all existing read receipt message IDs for this employee in one query
        var messageIdsArray = messageIds.ToArray();
        var existingReceiptMessageIds = await _db.MessageReadReceipts
            .Where(r => r.EmployeeId == employeeId && messageIdsArray.Contains(r.MessageId))
            .Select(r => r.MessageId)
            .ToListAsync();

        // Find message IDs that don't have receipts yet
        var messageIdsToMark = messageIds.Except(existingReceiptMessageIds).ToList();

        // Only proceed if there are messages to mark
        if (!messageIdsToMark.Any() && participant.LastReadAt.HasValue)
        {
            // All messages already read, just update LastReadAt if needed
            if ((DateTimeOffset.UtcNow - participant.LastReadAt.Value).TotalSeconds > 5)
            {
                participant.LastReadAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync();
            }
            return;
        }

        // Add read receipts for messages that don't have them
        foreach (var messageId in messageIdsToMark)
        {
            _db.MessageReadReceipts.Add(new MessageReadReceipt
            {
                MessageId = messageId,
                EmployeeId = employeeId,
                ReadAt = DateTimeOffset.UtcNow
            });
        }

        // Update participant's LastReadAt
        participant.LastReadAt = DateTimeOffset.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            var sqliteEx = ex.InnerException as SqliteException;
            if (sqliteEx != null && sqliteEx.SqliteErrorCode == 19)
            {
                return; // Unique constraint violation - ignore
            }
            throw;
        }
        catch (Exception ex)
        {
            var sqliteEx = ex.InnerException as SqliteException;
            if (sqliteEx != null && sqliteEx.SqliteErrorCode == 19)
            {
                return; // Unique constraint violation - ignore
            }
            throw;
        }
    }

    public async Task ArchiveOldMessagesAsync()
    {
        var cutoffDate = DateTimeOffset.UtcNow.AddDays(-30);
        var messagesToArchive = await _db.Messages
            .Where(m => m.CreatedAt < cutoffDate && !m.IsDeleted)
            .ToListAsync();

        foreach (var message in messagesToArchive)
        {
            var archived = new ArchivedMessage
            {
                OriginalMessageId = message.Id,
                ConversationId = message.ConversationId,
                SenderId = message.SenderId,
                Content = message.Content,
                CreatedAt = message.CreatedAt,
                EditedAt = message.EditedAt,
                ArchivedAt = DateTimeOffset.UtcNow
            };

            _db.ArchivedMessages.Add(archived);
            _db.Messages.Remove(message);
        }

        await _db.SaveChangesAsync();
    }

    public async Task DeleteOldArchivedMessagesAsync()
    {
        var cutoffDate = DateTimeOffset.UtcNow.AddYears(-1);
        var oldArchived = await _db.ArchivedMessages
            .Where(a => a.ArchivedAt < cutoffDate)
            .ToListAsync();

        _db.ArchivedMessages.RemoveRange(oldArchived);
        await _db.SaveChangesAsync();
    }

    public async Task<Conversation?> GetConversationByIdAsync(long conversationId)
    {
        var cacheKey = $"chat:conversation:{conversationId}";
        if (_cache.TryGetValue(cacheKey, out Conversation? cachedConversation))
        {
            return cachedConversation;
        }
        var conversation = await _db.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.Employee)
            .FirstOrDefaultAsync(c => c.Id == conversationId);
        
        if (conversation != null)
        {
            _cache.Set(cacheKey, conversation, TimeSpan.FromMinutes(5));
        }
        
        return conversation;
    }
}

