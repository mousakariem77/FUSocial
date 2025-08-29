using Models;

namespace Repository.IRepository;

public interface IUserRepository
{
    Task<List<User>> GetListUserAsync();
    Task ChangePassAsync(int id, string pass);
    Task<User> GetUserByIdAsync(long id);
    Task<User> CreateUserAsync(User user);
    Task<User> UpdateUserAsync(User user);
    Task DeleteUserAsync(int userId);
    Task<User> GetUserByUsernameAsync(string username);
    Task<User> GetUserByEmailAsync(string username);
    Task<User> UpdateUserImgAsync(long userId, string img);
    Task<User> UpdateUserCoverImgAsync(long userId, string img);
    Task<List<User>> GetListUserRandom(int count);
    Task LoginTimeUpdateAsync(long userId);
    Task LogoutTimeUpdateAsync(long userId);

    Task<List<User>> SearchUsersAsync(
        string? keyword,
        bool? isDeleted = false,
        string? genderFilter = null,
        DateOnly? dobFilter = null
    );

    Task<List<User>> GetFriendsBirthdayTodayAsync(long userId);

    Task<(List<User> Items, int TotalCount)> GetUsersWithPaginationAsync(
        string? keyword, bool? isDeleted, string? gender,
        DateOnly? dob, int offset, int limit, long? campusId = null);

    Task<int> GetTotalUsersCountAsync(string? keyword, bool? isDeleted, string? gender, DateOnly? dob,
        long? campusId = null);

    Task SoftDeleteUserAsync(int userId);
}