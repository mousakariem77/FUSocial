using Library.Repository.Interface;
using Models;
using Services.IService;

namespace Services.Service;

public class MessageService : IMessageService

{
    private readonly IMessageRepository _messageRepository;

    public MessageService(IMessageRepository messageRepository)
    {
        _messageRepository = messageRepository;
    }

    public Task<List<Message>> GetListMessagesService()
    {
        throw new NotImplementedException();
    }

    public Task<List<Message>> GetMessagesByGroupIdService(long groupId)
    {
        return _messageRepository.GetMessagesByGroupIdAsync(groupId);
    }

    public Task<List<Message>> GetMessagesByReceiverIdService(long receiverId)
    {
        throw new NotImplementedException();
    }


    public Task<Message> GetMessageByIdService(long id)
    {
        return _messageRepository.GetMessageByIdAsync(id);
    }


    public async Task<List<Message>> GetMessagesByUserIdsService(long user1Id, long user2Id)
    {
        var messages = await _messageRepository.GetMessagesByUserIdsAsync(user1Id, user2Id);
        Console.WriteLine(messages.Count + " messages found");
        return messages;
    }

    public async Task<List<Message>> GetMessagesByUserIdsService(long senderId, long receiverId, long viewerId)
    {
        var messages = await _messageRepository.GetMessagesByUserIdsAsync(senderId, receiverId, viewerId);
        Console.WriteLine(messages.Count + " messages found");
        return messages;
    }


    public async Task<Message> AddMessageService(long sender, long receiverid, string content,
        long? replyToMessageId = null)
    {
        var message = await _messageRepository.AddMessageAsync(sender, receiverid, content, replyToMessageId);
        return message;
    }

    public async Task<Message> AddMessageGroupService(long sender, long groupId, string content,
        long? replyToMessageId = null)
    {
        var message = await _messageRepository.AddMessageGroupAsync(sender, groupId, content, replyToMessageId);
        return message;
    }

    public async Task<bool> UpdateMessageService(long messageId, long userId, string newContent)
    {
        var message = await _messageRepository.UpdateMessageAsync(messageId, userId, newContent);
        return message;
    }

    public Task<bool> DeleteMessageService(long userId1, long userId2)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> LikeMessageService(long messageId, long userId)
    {
        return await _messageRepository.LikeMessageAsync(messageId, userId);
    }

    public async Task<bool> UnlikeMessageService(long messageId, long userId)
    {
        return await _messageRepository.UnlikeMessageAsync(messageId, userId);
    }


    public async Task<List<User>> GetUsersWhoMessagedWithMeService(long myUserId)
    {
        try
        {
            var userReciever = await _messageRepository.GetUsersWhoMessagedWithMeAsync(myUserId);
            // Console.WriteLine("day la usserRec: " + string.Join(", ", userReciever.Select(u => u.Username)));
            return userReciever;
        }
        catch (Exception e)
        {
            Console.WriteLine("Fail to get users who messaged with Me");
            throw;
        }
    }

    public Task<User?> GetUserByReceiverIdService(long receiverId)
    {
        throw new NotImplementedException();
    }


    public async Task<bool> DeleteAllMessagesBetweenUsersService(long userId1, long userId2)
    {
        try
        {
            return await _messageRepository.DeleteAllMessagesBetweenUsersAsync(userId1, userId2);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error deleting messages: " + ex.Message);
            throw;
        }
    }


    public async Task<bool> DeleteMessagesForUserService(long userId, long conversationPartnerId)
    {
        try
        {
            return await _messageRepository.DeleteMessagesForUserAsync(userId, conversationPartnerId);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error deleting messages: " + ex.Message);
            throw;
        }
    }


    public async Task<bool> DeleteMessageByIdService(long messageId)
    {
        try
        {
            return await _messageRepository.DeleteMessageByIdAsync(messageId);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error deleting message: " + ex.Message);
            throw;
        }
    }
}