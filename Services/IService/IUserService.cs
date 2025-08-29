using Models;

namespace Services.IService;

public interface IUserService
{
    Task<List<User>> GetUsersService();

    Task<User> GetUserByIdService(long id);

    Task<User> UpdateUserService(User user);

    Task<User> UpdateUserProfilePictureService(long id, string profilePicture);

    Task<List<User>> GetListUserRandom(int count);

    Task<User> UpdateUserCoverPictureService(long id, string profilePicture);

    Task<List<User>> SearchUsersService(
        string? keyword,
        bool? isDeleted = false,
        string? genderFilter = null,
        DateOnly? dobFilter = null
    );

    Task<List<User>> GetFriendsBirthdayTodayService(long userId);

    Task<(List<User> Items, int TotalCount)> GetUsersWithPaginationAsync(
        string? keyword, bool? isDeleted, string? gender,
        DateOnly? dob, int offset, int limit, long? campusId = null);

    Task<int> GetTotalUsersCountService(string? keyword, bool? isDeleted, string? gender, DateOnly? dob,
        long? campusId = null);
}