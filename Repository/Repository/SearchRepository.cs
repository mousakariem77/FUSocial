using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class SearchRepository : ISearchRepository
{
    private readonly FusContext _context;

    public SearchRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<(List<User> Users, List<Group> Groups, List<Post> Posts)> SearchAllAsync(string searchTerm,
        int currentUserId)
    {
        try
        {
            // Get user's friends
            var friendIds = await _context.Friends
                .Where(f => (f.UserId1 == currentUserId || f.UserId2 == currentUserId)
                            && f.Status == "active")
                .Select(f => f.UserId1 == currentUserId ? f.UserId2 : f.UserId1)
                .ToListAsync();

            // Search Users - Prioritize friends
            var users = await _context.Users
                .Where(u => (u.FullName.Contains(searchTerm) ||
                             u.Username.Contains(searchTerm)) &&
                            u.UserId != currentUserId)
                .Select(u => new { User = u, IsFriend = friendIds.Contains(u.UserId) })
                .OrderByDescending(x => x.IsFriend)
                .ThenBy(x => x.User.FullName)
                .Select(x => x.User)
                .Take(5)
                .ToListAsync();

            // Search Groups
            var groups = await _context.Groups
                .Where(g => g.Name.Contains(searchTerm) ||
                            g.Description.Contains(searchTerm))
                .Where(g => g.IsActive == true)
                .OrderByDescending(g => g.CreatedAt)
                .Take(5)
                .ToListAsync();

            // Search Posts
            var posts = await _context.Posts
                .Where(p => p.Content.Contains(searchTerm))
                .Where(p => p.Status == "active")
                .Include(p => p.User)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .ToListAsync();

            return (users, groups, posts);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in search: {ex.Message}");
            return (new List<User>(), new List<Group>(), new List<Post>());
        }
    }

    public async Task<List<User>> SearchUsersAsync(string searchTerm, int currentUserId, int page = 1,
        int pageSize = 10)
    {
        try
        {
            var friendIds = await _context.Friends
                .Where(f => (f.UserId1 == currentUserId || f.UserId2 == currentUserId)
                            && f.Status == "active")
                .Select(f => f.UserId1 == currentUserId ? f.UserId2 : f.UserId1)
                .ToListAsync();

            var users = await _context.Users
                .Where(u => (u.FullName.Contains(searchTerm) ||
                             u.Username.Contains(searchTerm)) &&
                            u.UserId != currentUserId)
                .Select(u => new { User = u, IsFriend = friendIds.Contains(u.UserId) })
                .OrderByDescending(x => x.IsFriend)
                .ThenBy(x => x.User.FullName)
                .Select(x => x.User)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return users;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in user search: {ex.Message}");
            return new List<User>();
        }
    }

    public async Task<List<Group>> SearchGroupsAsync(string searchTerm, int page = 1, int pageSize = 10)
    {
        try
        {
            return await _context.Groups
                .Where(g => g.Name.Contains(searchTerm) ||
                            g.Description.Contains(searchTerm))
                .Where(g => g.IsActive == true)
                .OrderByDescending(g => g.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in group search: {ex.Message}");
            return new List<Group>();
        }
    }

    public async Task<List<Post>> SearchPostsAsync(string searchTerm, int page = 1, int pageSize = 10)
    {
        try
        {
            return await _context.Posts
                .Where(p => p.Content.Contains(searchTerm))
                .Where(p => p.Status == "active")
                .Include(p => p.User)
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in post search: {ex.Message}");
            return new List<Post>();
        }
    }
}