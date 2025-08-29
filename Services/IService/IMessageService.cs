using Models;

namespace Services.IService;

public interface IMessageService
{
    Task<bool> DeleteAllMessagesBetweenUsersService(long userId1, long userId2);

    Task<Message> AddMessageGroupService(long sender, long groupId, string content,
        long? replyToMessageId = null);

    Task<List<Message>> GetMessagesByGroupIdService(long groupId);
    Task<bool> DeleteMessageByIdService(long messageId);
    Task<bool> DeleteMessagesForUserService(long userId, long conversationPartnerId);
    Task<List<Message>> GetListMessagesService();
    Task<List<Message>> GetMessagesByReceiverIdService(long receiverId);
    Task<Message> GetMessageByIdService(long id);
    Task<List<Message>> GetMessagesByUserIdsService(long user1Id, long user2Id);
    Task<List<Message>> GetMessagesByUserIdsService(long senderId, long receiverId, long viewerId);
    Task<Message> AddMessageService(long sender, long receiverid, string content, long? replyToMessageId = null);
    Task<bool> UpdateMessageService(long messageId, long userId, string newContent);
    Task<bool> DeleteMessageService(long userId1, long userId2);
    Task<List<User>> GetUsersWhoMessagedWithMeService(long myUserId);
    Task<User?> GetUserByReceiverIdService(long receiverId);
    Task<bool> LikeMessageService(long messageId, long userId);
    Task<bool> UnlikeMessageService(long messageId, long userId);
}