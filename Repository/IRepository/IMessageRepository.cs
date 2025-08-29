using Models;

namespace Library.Repository.Interface;

public interface IMessageRepository
{
    // Add these method signatures to the interface
    Task<bool> DeleteAllMessagesBetweenUsersAsync(long userId1, long userId2);

    Task<Message> AddMessageGroupAsync(long sender, long groupId, string content,
        long? replyToMessageId = null);

    Task<List<Message>> GetMessagesByGroupIdAsync(long groupId);
    Task<bool> DeleteMessageByIdAsync(long messageId);
    Task<bool> DeleteMessagesForUserAsync(long userId, long conversationPartnerId);
    Task<List<Message>> GetListMessagesAsync();
    Task<List<Message>> GetMessagesByReceiverIdAsync(long receiverId);
    Task<Message> GetMessageByIdAsync(long id);
    Task<List<Message>> GetMessagesByUserIdsAsync(long user1Id, long user2Id);
    Task<List<Message>> GetMessagesByUserIdsAsync(long senderId, long receiverId, long viewerId);
    Task<Message> AddMessageAsync(long sender, long receiverid, string content, long? replyToMessageId = null);
    Task<bool> UpdateMessageAsync(long messageId, long userId, string newContent);
    Task<bool> DeleteMessageAsync(long userId1, long userId2);
    Task<List<User>> GetUsersWhoMessagedWithMeAsync(long myUserId);
    Task<User?> GetUserByReceiverIdAsync(long receiverId);
    Task<bool> LikeMessageAsync(long messageId, long userId);
    Task<bool> UnlikeMessageAsync(long messageId, long userId);
}