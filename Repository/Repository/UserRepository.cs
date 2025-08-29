using Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class UserRepository : IUserRepository
{
    private readonly FusContext _context;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(FusContext context, ILogger<UserRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<User>> GetListUserAsync()
    {
        try
        {
            var users = await _context.Users.ToListAsync();
            return users;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving list of users.");
            throw new Exception(ex.Message);
        }
    }

    public async Task ChangePassAsync(int id, string pass)
    {
        try
        {
            var user = await GetUserByIdAsync(id);

            if (user == null)
                throw new KeyNotFoundException("User not found!");

            user.Password = pass;

            _context.Users.Update(user);

            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while changing user password.");
            throw new Exception(e.Message);
        }
    }

    public async Task<User> GetUserByIdAsync(long id)
    {
        try
        {
            return await _context.Users.FindAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving user by ID.");
            throw new Exception(ex.Message);
        }
    }

    public async Task<User> CreateUserAsync(User user)
    {
        try
        {
            if (user == null)
                throw new ArgumentNullException();

            var studentId = await _context.Users
                .Where(u => u.StudentId == user.StudentId)
                .Select(u => u.StudentId)
                .FirstOrDefaultAsync();

            var email = await _context.Users
                .Where(u => u.Email == user.Email)
                .Select(u => u.Email)
                .FirstOrDefaultAsync();

            if (email != null)
                throw new DuplicateEmailException();


            if (studentId != null)
                throw new DuplicateStudentIdException();


            await _context.Users.AddAsync(user);

            await _context.SaveChangesAsync();

            return user;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating user.");
            throw new Exception(ex.Message);
        }
    }

    public async Task<User> UpdateUserAsync(User user)
    {
        if (user == null) return null;

        var existingUser = await _context.Users.FindAsync(user.UserId);

        if (existingUser == null)
            return null;

        existingUser.FullName = user.FullName;
        existingUser.Username = user.Username;
        existingUser.Password = user.Password;
        existingUser.Email = user.Email;
        existingUser.PhoneNumber = user.PhoneNumber;
        existingUser.DateOfBirth = user.DateOfBirth;
        existingUser.Gender = user.Gender;
        existingUser.ProfilePicture = user.ProfilePicture;
        existingUser.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        return existingUser;
    }

    public async Task DeleteUserAsync(int userId)
    {
        var user = await GetUserByIdAsync(userId);

        if (user == null) return;

        _context.Users.Remove(user);

        await _context.SaveChangesAsync();
    }

    public async Task<User> GetUserByUsernameAsync(string username)
    {
        try
        {
            return await _context.Users.SingleOrDefaultAsync(u => u.Username.Equals(username));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving user by username.");
            throw new Exception(ex.Message);
        }
    }

    public async Task<User> GetUserByEmailAsync(string email)
    {
        try
        {
            return await _context.Users.SingleOrDefaultAsync(u => u.Email.Equals(email));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving user by email.");
            throw new Exception(ex.Message);
        }
    }

    public Task<User> UpdateUserImgAsync(long userId, string img)
    {
        try
        {
            var user = _context.Users.Find(userId);

            if (user == null)
                throw new KeyNotFoundException("User not found!");

            user.ProfilePicture = img;

            _context.Users.Update(user);

            _context.SaveChanges();

            return Task.FromResult(user);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating user profile picture.");
            throw new Exception(e.Message);
        }
    }

    public async Task<List<User>> GetListUserRandom(int count)
    {
        var users = new List<User>();

        try
        {
            users = _context.Users
                .Where(m => m.IsDeleted == false)
                .OrderBy(u => Guid.NewGuid())
                .Take(count)
                .ToList();

            if (users.Count <= 0) return null;

            return users;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error retrieving random user list!");
            return null;
        }
    }

    public async Task LoginTimeUpdateAsync(long userId)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                user.LoginAt = DateTime.Now;
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            }
            else
            {
                _logger.LogWarning("User with ID {UserId} not found for login time update.", userId);
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating user login time.");
        }
    }

    public async Task LogoutTimeUpdateAsync(long userId)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                user.LogoutAt = DateTime.Now;
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            }
            else
            {
                _logger.LogWarning("User with ID {UserId} not found for login time update.", userId);
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating user logout time.");
        }
    }

    public Task<User> UpdateUserCoverImgAsync(long userId, string img)
    {
        try
        {
            var user = _context.Users.Find(userId);

            if (user == null)
                throw new KeyNotFoundException("User not found!");

            user.CoverPicture = img;

            _context.Users.Update(user);

            _context.SaveChanges();

            return Task.FromResult(user);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while updating user cover picture.");
            throw new Exception(e.Message);
        }
    }

    public async Task<List<User>> SearchUsersAsync(
        string? keyword,
        bool? isDeleted = false,
        string? genderFilter = null,
        DateOnly? dobFilter = null
    )
    {
        try
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
                query = query.Where(u =>
                    (!string.IsNullOrEmpty(u.FullName) && u.FullName.ToLower().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(u.PhoneNumber) && u.PhoneNumber.ToLower().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(u.StudentId) && u.StudentId.ToLower().Contains(keyword)) ||
                    (!string.IsNullOrEmpty(u.Email) && u.Email.ToLower().Contains(keyword))
                );

            if (isDeleted != null) query = query.Where(u => u.IsDeleted == isDeleted);

            if (!string.IsNullOrWhiteSpace(genderFilter))
                query = query.Where(u => u.Gender != null && u.Gender.ToLower() == genderFilter.ToLower());

            if (dobFilter != null) query = query.Where(u => u.DateOfBirth == dobFilter);

            return await query.ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while searching users.");
            throw new Exception($"Error while searching users! {ex.Message}");
        }
    }

    public async Task<List<User>> GetFriendsBirthdayTodayAsync(long userId)
    {
        try
        {
            var today = DateOnly.FromDateTime(DateTime.Now);

            // Tách thành 2 query riêng biệt để tránh lỗi EF translation
            var friendsAsUser1 = await _context.Friends
                .Where(f => f.UserId1 == userId &&
                            f.Status == "accepted" &&
                            f.IsDeleted == false)
                .Include(f => f.UserId2Navigation)
                .Where(f => f.UserId2Navigation.DateOfBirth != null &&
                            f.UserId2Navigation.DateOfBirth.Value.Month == today.Month &&
                            f.UserId2Navigation.DateOfBirth.Value.Day == today.Day &&
                            f.UserId2Navigation.IsDeleted == false)
                .Select(f => f.UserId2Navigation)
                .ToListAsync();

            var friendsAsUser2 = await _context.Friends
                .Where(f => f.UserId2 == userId &&
                            f.Status == "accepted" &&
                            f.IsDeleted == false)
                .Include(f => f.UserId1Navigation)
                .Where(f => f.UserId1Navigation.DateOfBirth != null &&
                            f.UserId1Navigation.DateOfBirth.Value.Month == today.Month &&
                            f.UserId1Navigation.DateOfBirth.Value.Day == today.Day &&
                            f.UserId1Navigation.IsDeleted == false)
                .Select(f => f.UserId1Navigation)
                .ToListAsync();

            // Kết hợp 2 list và loại bỏ duplicate
            var allFriends = friendsAsUser1.Concat(friendsAsUser2).ToList();
            var uniqueFriends = allFriends.GroupBy(u => u.UserId).Select(g => g.First()).ToList();

            return uniqueFriends;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving friends with birthday today for user {UserId}.", userId);
            throw new Exception($"Error while retrieving friends with birthday today! {ex.Message}");
        }
    }

    public async Task<(List<User> Items, int TotalCount)> GetUsersWithPaginationAsync(
        string? keyword, bool? isDeleted, string? gender,
        DateOnly? dob, int offset, int limit, long? campusId = null)
    {
        var query = _context.Users.AsQueryable();

        // Bộ lọc
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.ToLower().Trim();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(keyword) ||
                u.Username.ToLower().Contains(keyword) ||
                u.Email.ToLower().Contains(keyword));
        }

        if (isDeleted.HasValue)
            query = query.Where(u => u.IsDeleted == isDeleted.Value);

        if (!string.IsNullOrEmpty(gender))
            query = query.Where(u => u.Gender == gender);

        if (dob.HasValue)
            query = query.Where(u => u.DateOfBirth == dob.Value);

        if (campusId.HasValue)
            query = query.Where(u => u.CampusId == campusId.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();

        return (items, totalCount);
    }


    public async Task<int> GetTotalUsersCountAsync(string? keyword, bool? isDeleted, string? gender, DateOnly? dob,
        long? campusId = null)
    {
        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(keyword) ||
                u.Username.ToLower().Contains(keyword) ||
                u.Email.ToLower().Contains(keyword));
        }

        if (isDeleted != null) query = query.Where(u => u.IsDeleted == isDeleted);

        if (!string.IsNullOrEmpty(gender)) query = query.Where(u => u.Gender == gender);

        if (dob != null) query = query.Where(u => u.DateOfBirth == dob);

        if (campusId != null) query = query.Where(u => u.CampusId == campusId);

        return await query.CountAsync();
    }


    public async Task SoftDeleteUserAsync(int userId)
    {
        var user = await GetUserByIdAsync(userId);
        if (user == null) return;

        user.IsDeleted = true;
        user.UpdatedAt = DateTime.Now;

        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }
}