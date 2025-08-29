using Models;

namespace Services.IService;

public interface IFriendService
{
    Task<Friend?> SendFriendRequestServiceAsync(int senderId, int receiverId);
    Task<Friend?> AcceptFriendRequestServiceAsync(int user1, int user2);
    Task<Friend> RejectFriendRequestServiceAsync(int user1, int user2);
    Task<List<Friend>> GetListFriendServiceAsync();
    Task<Friend> GetFriendByUsersServiceAsync(int userId, int userId2);
    Task<List<Friend>> GetFriendsByUserIdServiceAsync(int userId);
    Task DeleteFriendsByUserIdServiceAsync(int userId1, int userId2);
    Task DeleteFriendServiceAsync(int friendId);
}