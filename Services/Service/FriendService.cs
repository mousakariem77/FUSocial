using Library.Repository.Interface;
using Models;
using Services.IService;

namespace Services.Service;

public class FriendService : IFriendService
{
    private readonly IFriendRepository _friendRepository;

    public FriendService(IFriendRepository friendRepository)
    {
        _friendRepository = friendRepository;
    }

    public async Task<Friend?> SendFriendRequestServiceAsync(int senderId, int receiverId)
    {
        var sendfriend = await _friendRepository.SendFriendRequestAsync(senderId, receiverId);
        return sendfriend;
    }

    public Task<Friend?> AcceptFriendRequestServiceAsync(int user1, int user2)
    {
        var accept = _friendRepository.AcceptFriendRequestAsync(user1, user2);
        return accept;
    }

    public Task<Friend> RejectFriendRequestServiceAsync(int user1, int user2)
    {
        var reject = _friendRepository.RejectFriendRequestAsync(user1, user2);
        return reject;
    }

    public Task<List<Friend>> GetListFriendServiceAsync()
    {
        var list = _friendRepository.GetListFriend();
        return list;
    }

    public Task<Friend> GetFriendByUsersServiceAsync(int userId, int userId2)
    {
        var friend = _friendRepository.GetFriendByUsersAsync(userId, userId2);
        return friend;
    }


    public Task<List<Friend>> GetFriendsByUserIdServiceAsync(int userId)
    {
        var friend = _friendRepository.GetFriendsByUserIdAsync(userId);
        return friend;
    }


    public Task DeleteFriendsByUserIdServiceAsync(int userId1, int userId2)
    {
        var deleteFriend = _friendRepository.DeleteFriendsByUserIdAsync(userId1, userId2);
        return deleteFriend;
    }


    public Task DeleteFriendServiceAsync(int friendId)
    {
        var deleteFriend = _friendRepository.DeleteFriendAsync(friendId);
        return deleteFriend;
    }
}