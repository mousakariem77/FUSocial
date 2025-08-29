using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;

namespace Repository.Repository;

public class MessageRepository : IMessageRepository
{
    private readonly FusContext _context;
    private readonly ILogger<MessageRepository> _logger;

    public MessageRepository(FusContext context, ILogger<MessageRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger;
    }

    public MessageRepository()
    {
    }

    public async Task<List<Message>> GetListMessagesAsync()
    {
        try
        {
            return await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving list of messages: {ex.Message}");
            return new List<Message>();
        }
    }


    public async Task<List<Message>> GetMessagesByReceiverIdAsync(long receiverId)
    {
        try
        {
            var allMessages = await _context.Messages.Include(m => m.Sender).Include(m => m.Receiver).ToListAsync();
            Console.WriteLine($"Total messages: {allMessages.Count}");

            var messages = allMessages.Where(m => m.ReceiverId == receiverId).ToList();

            Console.WriteLine($"Messages with ReceiverId {receiverId}: {messages.Count}");

            return messages;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving messages by ReceiverId: {ex.Message}");
            return new List<Message>();
        }
    }

    public async Task<List<Message>> GetMessagesByUserIdsAsync(long senderId, long receiverId, long viewerId)
    {
        try
        {
            // Lấy tất cả tin nhắn giữa hai người dùng
            var allMessages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => (m.SenderId == senderId && m.ReceiverId == receiverId) ||
                            (m.SenderId == receiverId && m.ReceiverId == senderId))
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            // Lọc tin nhắn dựa trên viewerId (người đang xem)
            // Chỉ hiển thị tin nhắn mà người xem chưa xóa
            var filteredMessages = allMessages.Where(m =>
                    // Nếu người xem là người gửi tin nhắn, kiểm tra xem họ đã xóa tin nhắn chưa
                    (m.SenderId == viewerId && !m.DeletedBySender.Value) ||
                    // Nếu người xem là người nhận tin nhắn, kiểm tra xem họ đã xóa tin nhắn chưa
                    (m.ReceiverId == viewerId && !m.DeletedByReceiver.Value)
                )
                .ToList();

            return filteredMessages;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error retrieving messages between users: {ex.Message}");
            return new List<Message>(); // Return empty list instead of null
        }
    }

    public async Task<Message> GetMessageByIdAsync(long id)
    {
        try
        {
            var message = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .SingleOrDefaultAsync(m => m.MessageId == id);

            return message ?? new Message();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving message by ID: {ex.Message}");
            return new Message();
        }
    }

    public async Task<List<Message>> GetMessagesByUserIdsAsync(long senderId, long receiverId)
    {
        try
        {
            return await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => (m.SenderId == senderId && m.ReceiverId == receiverId) ||
                            (m.SenderId == receiverId && m.ReceiverId == senderId))
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving messages between users: {ex.Message}");
            return null;
        }
    }


    // Add these methods inside the MessageRepository class
    public async Task<bool> DeleteAllMessagesBetweenUsersAsync(long userId1, long userId2)
    {
        try
        {
            _logger.LogInformation($"Attempting to delete all messages between user {userId1} and user {userId2}");

            // Lọc các tin nhắn giữa hai người, không ảnh hưởng tới tin nhắn với người khác
            var messages = await _context.Messages
                .Where(m =>
                    (m.SenderId == userId1 && m.ReceiverId == userId2) ||
                    (m.SenderId == userId2 && m.ReceiverId == userId1))
                .ToListAsync();

            if (!messages.Any())
            {
                _logger.LogWarning($"No messages found between user {userId1} and user {userId2}");
                return false;
            }

            foreach (var message in messages) _context.Messages.Remove(message);
            //// Soft delete - gắn cờ IsDeleted
            //foreach (var message in messages)
            //{
            //    message.IsDeleted = true;
            //    message.DeletedBy = userId1; // hoặc userId2, tuỳ vào ai là người thực hiện xoá
            //    message.UpdatedAt = DateTime.UtcNow;
            //}

            var result = await _context.SaveChangesAsync();

            _logger.LogInformation(
                $"Successfully soft deleted {result} messages between user {userId1} and user {userId2}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting messages between user {userId1} and user {userId2}");
            return false;
        }
    }

    public async Task<bool> DeleteMessageByIdAsync(long messageId)
    {
        try
        {
            _logger.LogInformation($"Attempting to delete message ID: {messageId}");

            var message = await _context.Messages
                .FindAsync(messageId);

            if (message == null)
            {
                _logger.LogWarning($"Message with ID {messageId} not found");
                return false;
            }

            _context.Messages.Remove(message);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Successfully deleted message ID: {messageId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting message ID: {messageId}");
            return false;
        }
    }

    public async Task<Message> AddMessageAsync(long sender, long receiverid, string content,
        long? replyToMessageId = null)
    {
        try
        {
            var message = new Message
            {
                Content = content,
                SenderId = sender,
                CreatedAt = DateTime.Now,
                ReceiverId = receiverid,
                ReplyToMessageId = replyToMessageId,
                Status = "sent",
                DeletedByReceiver = false,
                DeletedBySender = false
            };
            await _context.Messages.AddAsync(message);
            await _context.SaveChangesAsync();
            return message;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error adding message: {ex.Message}");
            return null;
        }
    }

    public async Task<Message> AddMessageGroupAsync(long sender, long groupId, string content,
        long? replyToMessageId = null)
    {
        try
        {
            var message = new Message
            {
                Content = content,
                SenderId = sender,
                CreatedAt = DateTime.Now,
                GroupId = groupId,
                ReplyToMessageId = replyToMessageId,
                IsGroupMessage = true,
                Status = "sent",
                DeletedByReceiver = false,
                DeletedBySender = false
            };
            await _context.Messages.AddAsync(message);
            await _context.SaveChangesAsync();
            return message;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error adding group message: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> LikeMessageAsync(long messageId, long userId)
    {
        var message = await _context.Messages.FindAsync(messageId);
        if (message == null) return false;
        if (message.SenderId != userId && message.ReceiverId != userId) return false;
        message.Like = true;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UnlikeMessageAsync(long messageId, long userId)
    {
        var message = await _context.Messages.FindAsync(messageId);
        if (message == null) return false;
        if (message.SenderId != userId && message.ReceiverId != userId) return false;
        message.Like = false;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateMessageAsync(long messageId, long userId, string newContent)
    {
        try
        {
            var message = await _context.Messages.FindAsync(messageId);
            if (message == null || message.SenderId != userId) return false;
            message.Content = newContent;
            message.Status = "edited";
            message.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error updating message ID: {messageId}");
            return false;
        }
    }

    public async Task<bool> DeleteMessageAsync(long userId1, long userId2)
    {
        try
        {
            // Find all messages exchanged between the two users
            var messages = await _context.Messages
                .Where(m => (m.SenderId == userId1 && m.ReceiverId == userId2) ||
                            (m.SenderId == userId2 && m.ReceiverId == userId1))
                .ToListAsync();

            if (!messages.Any()) return false; // No messages found between the users

            // Remove all messages found between the users
            _context.Messages.RemoveRange(messages);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deleting messages between users: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> DeleteMessagesForUserAsync(long userId, long conversationPartnerId)
    {
        try
        {
            _logger.LogInformation(
                $"Attempting to delete messages for user {userId} in conversation with user {conversationPartnerId}");

            // Lọc tin nhắn giữa hai ngườ i
            var messages = await _context.Messages
                .Where(m =>
                    (m.SenderId == userId && m.ReceiverId == conversationPartnerId) ||
                    (m.SenderId == conversationPartnerId && m.ReceiverId == userId))
                .ToListAsync();

            if (!messages.Any())
            {
                _logger.LogWarning($"No messages found between user {userId} and user {conversationPartnerId}");
                return false;
            }

            // Đánh dấu các tin nhắn đã bị xóa bởi người dùng này
            foreach (var message in messages)
            {
                // Nếu người dùng là người gửi
                if (message.SenderId == userId)
                {
                    message.DeletedBySender = true;
                    message.UpdatedAt = DateTime.UtcNow;
                }
                // Nếu người dùng là người nhận
                else if (message.ReceiverId == userId)
                {
                    message.DeletedByReceiver = true;
                    message.UpdatedAt = DateTime.UtcNow;
                }

                // Nếu cả người gửi và người nhận đều đã xóa tin nhắn, cân nhắc xóa hoàn toàn
                if (message.DeletedBySender == true && message.DeletedByReceiver == true)
                    // message.IsDeleted = true;
                    // Hoặc có thể xóa hoàn toàn khỏi database nếu muốn
                    _context.Messages.Remove(message);
            }

            var result = await _context.SaveChangesAsync();

            _logger.LogInformation($"Successfully marked {result} messages as deleted for user {userId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting messages for user {userId}");
            return false;
        }
    }

    public async Task<List<User>> GetUsersWhoMessagedWithMeAsync(long myUserId)
    {
        try
        {
            // Retrieve friend user IDs
            var friendUserIds = await _context.Friends
                .Where(f => (f.UserId1 == myUserId || f.UserId2 == myUserId) && f.Status == "Accepted")
                .Select(f => f.UserId1 == myUserId ? f.UserId2 : f.UserId1)
                .Distinct()
                .ToListAsync();
            _logger.LogInformation($"Found {friendUserIds.Count} friend IDs for user {myUserId}");


            // Get user details of these friend IDs
            var users = await _context.Users
                .Where(u => friendUserIds.Contains(u.UserId))
                .OrderBy(u => u.Username) // You can change this ordering as needed
                .ToListAsync();

            return users;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting friends for user {myUserId}");

            Console.WriteLine($"Error retrieving users who messaged with me: {ex.Message}");
            return new List<User>();
        }
    }

    public async Task<User?> GetUserByReceiverIdAsync(long receiverId)
    {
        try
        {
            var message = await _context.Messages
                .Include(m => m.Receiver)
                .SingleOrDefaultAsync(m => m.ReceiverId == receiverId);
            return message?.Receiver;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving user by Receiver ID: {ex.Message}");
            return null;
        }
    }


    public async Task<List<Message>> GetMessagesByGroupIdAsync(long groupId)
    {
        try
        {
            return await _context.Messages
                .Include(m => m.Sender)
                .Where(m => m.GroupId == groupId && m.IsGroupMessage == true)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting group messages");
            throw;
        }
    }
}