using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class FriendRepository : IFriendRepository
{
    private readonly FusContext _context;

    public FriendRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<Friend?> SendFriendRequestAsync(int senderId, int receiverId)
    {
        try
        {
            var existingFriend = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    (f.UserId1 == senderId && f.UserId2 == receiverId) ||
                    (f.UserId1 == receiverId && f.UserId2 == senderId));

            if (existingFriend != null) throw new Exception("Friend request already exists or you're already friends.");

            var friend = new Friend
            {
                UserId1 = senderId,
                UserId2 = receiverId,
                CreatedAt = DateTime.Now,
                Status = "Pending"
            };

            _context.Friends.Add(friend);
            await _context.SaveChangesAsync();

            return friend;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending friend request: {ex.Message}");
            return null;
        }
    }

    public async Task<Friend?> AcceptFriendRequestAsync(int senderId, int receiverId)
    {
        try
        {
            var friend = await _context.Friends
                .FirstOrDefaultAsync(f => f.UserId1 == senderId && f.UserId2 == receiverId && f.Status == "Pending");

            if (friend == null)
                throw new Exception("Friend request not found or already processed.");

            friend.Status = "Accepted";
            await _context.SaveChangesAsync();

            return friend;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error accepting friend request: {ex.Message}");
            return null;
        }
    }

    public async Task<Friend> RejectFriendRequestAsync(int senderId, int receiverId)
    {
        try
        {
            var friend = await _context.Friends
                .FirstOrDefaultAsync(f => f.UserId1 == senderId && f.UserId2 == receiverId && f.Status == "Pending");

            if (friend == null)
                throw new Exception("Friend request not found or already processed.");

            friend.Status = "Rejected";
            await _context.SaveChangesAsync();

            return friend;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error rejecting friend request: {ex.Message}");
            return null;
        }
    }

    public async Task<List<Friend>> GetListFriend()
    {
        try
        {
            return await _context.Friends
                .Where(s => s.Status == "Accepted")
                .Include(f => f.UserId1Navigation)
                .Include(f => f.UserId2Navigation)
                .OrderBy(f => f.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving list of friends: {ex.Message}");
            return new List<Friend>();
        }
    }

    public async Task<Friend?> GetFriendByUsersAsync(int user1Id, int user2Id)
    {
        try
        {
            return await _context.Friends
                .Where(f => (f.UserId1 == user1Id && f.UserId2 == user2Id) ||
                            (f.UserId1 == user2Id && f.UserId2 == user1Id))
                .Include(f => f.UserId1Navigation)
                .Include(f => f.UserId2Navigation)
                .FirstOrDefaultAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving friend by users: {ex.Message}");
            return null;
        }
    }


    public async Task<List<Friend>> GetFriendsByUserIdAsync(int userId)
    {
        try
        {
            return await _context.Friends
                .Where(f => f.UserId1 == userId || f.UserId2 == userId)
                .Include(f => f.UserId1Navigation)
                .Include(f => f.UserId2Navigation)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving friends by user ID: {ex.Message}");
            return new List<Friend>();
        }
    }

    public async Task DeleteFriendsByUserIdAsync(int userId1, int userId2)
    {
        try
        {
            // Tìm mối quan hệ bạn bè giữa hai userId
            var friendship = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    (f.UserId1 == userId1 && f.UserId2 == userId2) ||
                    (f.UserId1 == userId2 && f.UserId2 == userId1));

            // Nếu tìm thấy mối quan hệ, xóa nó
            if (friendship != null)
            {
                _context.Friends.Remove(friendship);
                await _context.SaveChangesAsync();
            }
            else
            {
                Console.WriteLine("Không tìm thấy mối quan hệ bạn bè giữa hai người dùng.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deleting friendship: {ex.Message}");
        }
    }

    public async Task DeleteFriendAsync(int friendId)
    {
        try
        {
            var friend = await _context.Friends.FindAsync(friendId);

            if (friend == null) return;

            _context.Friends.Remove(friend);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deleting friend: {ex.Message}");
        }
    }
}