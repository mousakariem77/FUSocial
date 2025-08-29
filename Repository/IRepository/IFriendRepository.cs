using Models;

namespace Library.Repository.Interface;

public interface IFriendRepository
{
    Task<Friend?> SendFriendRequestAsync(int senderId, int receiverId);
    Task<Friend?> AcceptFriendRequestAsync(int user1, int user2);
    Task<Friend> RejectFriendRequestAsync(int user1, int user2);
    Task<List<Friend>> GetListFriend();
    Task<Friend> GetFriendByUsersAsync(int userId, int userId2);
    Task<List<Friend>> GetFriendsByUserIdAsync(int userId);
    Task DeleteFriendsByUserIdAsync(int userId1, int userId2);
    Task DeleteFriendAsync(int friendId);
}