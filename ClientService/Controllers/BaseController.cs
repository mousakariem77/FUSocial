using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ClientService.Controllers;

public class BaseController : Controller
{
    protected readonly ApiResponse _apiResponse;
    protected readonly IFriendsCache _friendsCache;
    protected readonly ILogger<BaseController> _logger;
    protected readonly TokenHelper _tokenHelper;

    public BaseController(
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
    {
        _friendsCache = friendsCache;
        _apiResponse = apiResponse;
        _tokenHelper = tokenHelper;
        _logger = logger;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Kiểm tra token một lần duy nhất
        var authToken = Request.Cookies["AuthToken"];
        _logger.LogInformation("AuthToken exists: {HasToken}", !string.IsNullOrEmpty(authToken));

        if (!string.IsNullOrEmpty(authToken))
        {
            var userId = GetUserId(); // Sử dụng method đã hoạt động
            _logger.LogInformation("BaseController - GetUserId() returned: {UserId}", userId);

            if (userId > 0)
            {
                try
                {
                    await LoadFriendsListForLayout(userId);

                    _logger.LogInformation("Successfully loaded friends for user {UserId}", userId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error loading friends list for user {UserId}", userId);
                    ViewBag.MyFriends = new List<MyFriendDTO>();
                }
            }
            else
            {
                _logger.LogWarning("Invalid user ID: {UserId}", userId);
                ViewBag.MyFriends = new List<MyFriendDTO>();
            }
        }
        else
        {
            _logger.LogInformation("No auth token - setting empty friends list");
            ViewBag.MyFriends = new List<MyFriendDTO>();
        }

        await next();
    }

    private async Task LoadFriendsListForLayout(int userId)
    {
        try
        {
            // Kiểm tra cache trước
            var cachedFriends = await _friendsCache.GetFriendsAsync(userId);

            if (cachedFriends.Any())
            {
                ViewBag.MyFriends = cachedFriends;
                return;
            }

            // Load API
            var friendsList = await GetUserFriends(userId);

            if (friendsList.Any())
            {
                // Lưu vào cache
                await _friendsCache.SetFriendsAsync(userId, friendsList);
                ViewBag.MyFriends = friendsList;
            }
            else
            {
                ViewBag.MyFriends = new List<MyFriendDTO>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to load friends for user {userId}");
            ViewBag.MyFriends = new List<MyFriendDTO>();
        }
    }

    private async Task<List<MyFriendDTO>> LoadFriendsFromApi(int userId)
    {
        try
        {
            var responseFriend = await _apiResponse.GetTAsync<List<FriendDTO>>($"api/Friend/Getlistfriends/{userId}");

            if (!responseFriend.IsSuccess || responseFriend.Result == null)
            {
                _logger.LogWarning($"API call failed for user {userId}: {responseFriend.Message}");
                return new List<MyFriendDTO>();
            }

            var friendsList = new List<MyFriendDTO>();

            foreach (var friendDto in responseFriend.Result)
                try
                {
                    if (friendDto.UserId2Navigation == null)
                    {
                        _logger.LogWarning($"Null navigation for UserId2={friendDto.UserId2}");
                        continue;
                    }

                    var myFriend = new MyFriendDTO(
                        friendDto.UserId2,
                        friendDto.UserId2Navigation.FullName ?? "Unknown User",
                        friendDto.UserId2Navigation.ProfilePicture
                    );

                    friendsList.Add(myFriend);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error converting friend data for UserId2={friendDto.UserId2}");
                }

            return friendsList;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Exception loading friends from API for user {userId}");
            return new List<MyFriendDTO>();
        }
    }

    private async Task<List<MyFriendDTO>> GetUserFriends(long userId)
    {
        try
        {
            var responseFriend = await _apiResponse.GetTAsync<List<FriendDTO>>($"api/Friend/Getlistfriends/{userId}");

            if (!responseFriend.IsSuccess || responseFriend.Result == null)
            {
                _logger.LogWarning("Failed to get friends list for user {UserId}: {Message}", userId,
                    responseFriend?.Message);
                return new List<MyFriendDTO>();
            }

            var friends = responseFriend.Result;
            var friendsList = new List<MyFriendDTO>();

            foreach (var friend in friends)
                if (friend.Status?.ToLower() == "accepted")
                {
                    MyFriendDTO? friendUser = null;

                    if (friend.UserId1 == userId && friend.UserId2Navigation != null)
                        friendUser = new MyFriendDTO(
                            friend.UserId2Navigation.UserId,
                            friend.UserId2Navigation.FullName ?? "Unknown User",
                            friend.UserId2Navigation.ProfilePicture,
                            friend.UserId2Navigation.LogoutAt < friend.UserId2Navigation.LoginAt
                        );
                    else if (friend.UserId2 == userId && friend.UserId1Navigation != null)
                        friendUser = new MyFriendDTO(
                            friend.UserId1Navigation.UserId,
                            friend.UserId1Navigation.FullName ?? "Unknown User",
                            friend.UserId1Navigation.ProfilePicture,
                            friend.UserId1Navigation.LogoutAt < friend.UserId1Navigation.LoginAt
                        );

                    if (friendUser != null) friendsList.Add(friendUser);
                }

            _logger.LogInformation("Successfully retrieved {Count} friends for user {UserId}", friendsList.Count,
                userId);
            return friendsList;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting friends list for user {UserId}", userId);
            return new List<MyFriendDTO>();
        }
    }


    protected int GetUserIdFromToken()
    {
        try
        {
            var currentUserId = 0;
            var token = Request.Cookies["AuthToken"];
            if (string.IsNullOrEmpty(token))
            {
                token = HttpContext.Session.GetString("AuthToken");
                if (string.IsNullOrEmpty(token)) return 0;
            }

            currentUserId = (int)_tokenHelper.GetIdFromToken(token);
            return Convert.ToInt32(currentUserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user ID from token");
            return 0;
        }
    }

    protected int GetUserId()
    {
        try
        {
            var currentUserId = _tokenHelper.GetUserIdentifier();
            return Convert.ToInt32(currentUserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user ID from token");
            return 0;
        }
    }

    protected async Task RefreshFriendsListIfExpired(TimeSpan cacheExpiration)
    {
        var userId = GetUserId();
        if (userId > 0)
        {
            var isExpired = await _friendsCache.IsCacheExpired(userId, cacheExpiration);
            if (isExpired)
            {
                await _friendsCache.ClearFriends(userId);
                _logger.LogInformation($"Cache expired - cleared friends cache for user {userId}");
            }
        }
    }

    protected async Task<List<MyFriendDTO>> ReloadFriends(int? userId = null, bool forceReload = false)
    {
        try
        {
            // Lấy userId từ token nếu không được truyền vào
            var targetUserId = userId ?? GetUserId();

            if (targetUserId <= 0)
            {
                _logger.LogWarning("Cannot reload friends: Invalid user ID");
                return new List<MyFriendDTO>();
            }

            // Nếu forceReload = true, xóa cache cũ
            if (forceReload)
            {
                await _friendsCache.ClearFriends(targetUserId);
            }
            else
            {
                // Kiểm tra cache hiện tại
                var cachedFriends = await _friendsCache.GetFriendsAsync(targetUserId);
                if (cachedFriends.Any())
                {
                    ViewBag.MyFriends = cachedFriends;
                    return cachedFriends;
                }
            }

            // Load danh sách bạn bè mới từ API
            var freshFriendsList = await GetUserFriends(targetUserId);

            if (freshFriendsList.Any())
                // Cập nhật cache với danh sách mới
                await _friendsCache.SetFriendsAsync(targetUserId, freshFriendsList);

            // Cập nhật ViewBag cho layout
            ViewBag.MyFriends = freshFriendsList;
            return freshFriendsList;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while reloading friends for user {UserId}", userId);

            // Fallback về danh sách rỗng
            var emptyList = new List<MyFriendDTO>();
            ViewBag.MyFriends = emptyList;
            return emptyList;
        }
    }

    protected UserViewModel GetCurrentUserFromToken()
    {
        // Cache trong request scope để tránh parse token nhiều lần
        if (HttpContext.Items.TryGetValue("CurrentUser", out var cachedUser) && cachedUser is UserViewModel)
            return (UserViewModel)cachedUser;

        var currentUser = new UserViewModel();
        var token = Request.Cookies["AuthToken"];

        if (!string.IsNullOrEmpty(token))
            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (handler.ReadToken(token) is JwtSecurityToken jsonToken)
                {
                    currentUser.UserId =
                        long.Parse(jsonToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value ??
                                   "0");
                    currentUser.FullName =
                        jsonToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value ?? "User";
                    currentUser.Email = jsonToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value ??
                                        string.Empty;
                    currentUser.ProfilePicture = jsonToken.Claims.FirstOrDefault(c => c.Type == "img")?.Value ??
                                                 "/img/default-avatar.png";

                    // Cache lại cho các lần gọi sau trong cùng request
                    HttpContext.Items["CurrentUser"] = currentUser;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading information from token");
                currentUser.FullName = "User";
            }

        return currentUser;
    }
}