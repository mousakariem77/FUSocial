using System.Diagnostics;
using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;
using ErrorViewModel = ClientService.Models.ErrorViewModel;

namespace ClientService.Controllers;

public class HomeController : BaseController
{
    private readonly ApiService _apiService;

    public HomeController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<HomeController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _apiService = apiService;
    }

    protected UserViewModel CurrentUser => GetCurrentUserFromToken();

    public async Task<IActionResult> Index()
    {
        try
        {
            var userId = GetUserIdFromToken();

            // ✅ Early null check
            if (userId == null)
            {
                _logger.LogWarning("User ID not found in token, redirecting to login");
                return RedirectToAction("Login", "Auth");
            }

            ViewBag.CurrentUserId = userId;
            ViewBag.CurrentUserFullName = CurrentUser?.FullName; // ✅ Safe navigation
            ViewBag.CurrentUserProfilePicture = CurrentUser?.ProfilePicture; // ✅ Safe navigation

            var posts = new List<PostViewModel>();
            var user = new UserDTO();
            var listFriendDOB = new List<UserDTO>();

            try
            {
                // ✅ Execute API calls concurrently for better performance
                var postsTask = _apiResponse.GetTAsync<List<PostViewModel>>("api/Post");
                var userTask = _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{userId}");
                var friendsTask = _apiResponse.GetTAsync<List<UserDTO>>($"api/user/birthday/{userId}");

                await Task.WhenAll(postsTask, userTask, friendsTask);

                var response = await postsTask;
                var responseUser = await userTask;
                var responseFriends = await friendsTask;

                if (response.IsSuccess && response.Result != null)
                {
                    posts = response.Result;

                    // ✅ Improved LINQ with better readability
                    posts = posts.Where(post => post.AccessModifier switch
                    {
                        "Public" => true,
                        "Private" => post.UserId == userId,
                        _ => true
                    }).ToList();

                    // ✅ Extract method for better readability
                    ProcessPostsData(posts);

                    posts = posts.OrderByDescending(p => p.CreatedAt).ToList();
                    user = responseUser.Result ?? new UserDTO();
                    listFriendDOB = responseFriends.Result ?? new List<UserDTO>(); // ✅ Null safety

                    // ✅ Structured logging
                    _logger.LogInformation("Loaded {PostCount} posts with access control for user {UserId}",
                        posts.Count, userId);
                }
                else
                {
                    _logger.LogWarning("API returned error: {Message}", response.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading posts list with access control for user {UserId}", userId);
            }

            var homeViewModel = new HomeViewModel
            {
                Posts = posts,
                User = user,
                birthDayFriend = listFriendDOB
            };

            return View(homeViewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading home page");

            // ✅ Better error checking
            if (IsAuthenticationError(ex))
                return RedirectToAction("Login", "Auth");

            return View("Error",
                new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    // ✅ Extract method for post processing
    private void ProcessPostsData(List<PostViewModel> posts)
    {
        foreach (var post in posts)
        {
            // Clean up empty image arrays
            if (post.ImageUrls != null && !post.ImageUrls.Any() && string.IsNullOrEmpty(post.MediaUrl))
                post.ImageUrls = null;

            // Validate shared posts
            if (post.SharedPostId.HasValue && post.OriginalPost == null)
                _logger.LogWarning("Post {PostId} has SharedPostId={SharedPostId} but OriginalPost is null",
                    post.PostId, post.SharedPostId);

            // Clean up original post images
            if (post.OriginalPost?.ImageUrls != null &&
                !post.OriginalPost.ImageUrls.Any() &&
                string.IsNullOrEmpty(post.OriginalPost.MediaUrl))
                post.OriginalPost.ImageUrls = null;
        }
    }

    private static bool IsAuthenticationError(Exception ex)
    {
        return ex.Message.Contains("401", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("authentication", StringComparison.OrdinalIgnoreCase);
    }
}