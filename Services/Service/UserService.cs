using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class UserService : IUserService
{
    private readonly ILogger<UserService> _logger;
    private readonly ISmtpService _smtpService;
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository, ILogger<UserService> logger, ISmtpService smtpService)
    {
        _smtpService = smtpService;
        _userRepository = userRepository;
        _logger = logger;
    }


    public async Task<List<User>> GetUsersService()
    {
        try
        {
            _logger.LogInformation("Fetching all users from the database.");
            var users = await _userRepository.GetListUserAsync();

            if (users.Count == 0) _logger.LogWarning("No users found.");

            return users;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while getting users");
            throw;
        }
    }

    public async Task<List<User>> GetListUserRandom(int count)
    {
        try
        {
            _logger.LogInformation("Fetching random users.");

            var users = await _userRepository.GetListUserRandom(count);
            if (users.Count == 0) _logger.LogWarning("No users found.");

            return users;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while getting randoms users");
            throw;
        }
    }

    public async Task<User> GetUserByIdService(long id)
    {
        try
        {
            _logger.LogInformation("Fetching user with ID: {UserId}", id);
            var user = await _userRepository.GetUserByIdAsync(id);

            if (user == null) _logger.LogWarning("User not found with ID: {UserId}", id);

            return user;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while getting user by ID: {UserId}", id);
            throw;
        }
    }

    public async Task<User> UpdateUserService(User user)
    {
        try
        {
            _logger.LogInformation("Updating user with ID: {UserId}", user.UserId);
            var userUpdate = await _userRepository.UpdateUserAsync(user);
            _logger.LogInformation("User with ID: {UserId} updated successfully.", user.UserId);
            return userUpdate;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while updating user");
            throw;
        }
    }

    public async Task<User> UpdateUserProfilePictureService(long id, string profilePicture)
    {
        try
        {
            _logger.LogInformation("Updating profile picture for user with ID: {UserId}", id);
            var user = await _userRepository.UpdateUserImgAsync(id, profilePicture);
            _logger.LogInformation("Profile picture updated successfully for user with ID: {UserId}", id);
            return user;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while updating user profile picture");
            throw;
        }
    }

    public async Task<User> UpdateUserCoverPictureService(long id, string coverPicture)
    {
        try
        {
            _logger.LogInformation("Updating cover picture for user with ID: {UserId}", id);
            var user = await _userRepository.UpdateUserCoverImgAsync(id, coverPicture);
            _logger.LogInformation("Cover picture updated successfully for user with ID: {UserId}", id);
            return user;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while updating user cover picture");
            throw;
        }
    }

    public async Task<List<User>> SearchUsersService(
        string? keyword,
        bool? isDeleted = false,
        string? genderFilter = null,
        DateOnly? dobFilter = null
    )
    {
        try
        {
            _logger.LogInformation(
                "Searching for users with keyword: {Keyword}, isDeleted: {IsDeleted}, gender: {Gender}, dob: {DOB}",
                keyword, isDeleted, genderFilter, dobFilter);

            var users = await _userRepository.SearchUsersAsync(keyword, isDeleted, genderFilter, dobFilter);

            if (users.Count == 0)
                _logger.LogWarning("No users found with keyword: {Keyword}", keyword);

            return users;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while searching for users.");
            throw new Exception($"Error while searching for users: {e.Message}");
        }
    }

    public Task<List<User>> GetFriendsBirthdayTodayService(long userId)
    {
        try
        {
            _logger.LogInformation("Fetching friends' birthdays for user with ID: {UserId}", userId);
            var users = _userRepository.GetFriendsBirthdayTodayAsync(userId);
            return users;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while getting friends' birthdays for user with ID: {UserId}", userId);
            throw new Exception($"Error while getting friends' birthdays: {e.Message}");
        }
    }

    public async Task<(List<User> Items, int TotalCount)> GetUsersWithPaginationAsync(
        string? keyword, bool? isDeleted, string? gender,
        DateOnly? dob, int offset, int limit, long? campusId = null)
    {
        try
        {
            return await _userRepository.GetUsersWithPaginationAsync(keyword, isDeleted, gender, dob, offset, limit,
                campusId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating filtered user list! {e.Message}");
        }
    }

    public async Task<int> GetTotalUsersCountService(string? keyword, bool? isDeleted, string? gender, DateOnly? dob,
        long? campusId = null)
    {
        try
        {
            return await _userRepository.GetTotalUsersCountAsync(keyword, isDeleted, gender, dob, campusId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting filtered users! {e.Message}");
        }
    }
}