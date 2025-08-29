using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class SearchController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<SearchController> _logger;
    private readonly TokenHelper _tokenHelper;

    public SearchController(
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<SearchController> logger)
    {
        _apiResponse = apiResponse;
        _tokenHelper = tokenHelper;
        _logger = logger;
    }

    private int? GetUserId()
    {
        var token = Request.Cookies["AuthToken"];
        if (string.IsNullOrEmpty(token)) return null;
        var userId = _tokenHelper.GetIdFromToken(token);
        return userId;
    }

    public IActionResult Index(string keyword)
    {
        var viewModel = new SearchViewModel
        {
            Keyword = keyword,
            Posts = new List<PostDTO>(),
            Post = new List<PostViewModel>(),
            Users = new List<UserDTO>()
        };

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            ViewBag.SearchKeyword = keyword;

            try
            {
                // Sử dụng method mới có friend status
                var userSearchTask = SearchUsersWithFriendStatusAsync(keyword);
                var postSearchTask = SearchPostsAsync(keyword);

                Task.WaitAll(userSearchTask, postSearchTask);

                viewModel.Users = userSearchTask.Result ?? new List<UserDTO>();
                viewModel.Post = postSearchTask.Result ?? new List<PostViewModel>();

                _logger.LogInformation(
                    "Search completed for keyword '{Keyword}': Found {UserCount} users and {PostCount} posts",
                    keyword, viewModel.Users.Count, viewModel.Posts.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during search operation for keyword: {Keyword}", keyword);
                ViewBag.Error = "Đã xảy ra lỗi khi tìm kiếm. Vui lòng thử lại sau.";
            }
        }

        return View(viewModel);
    }

    private async Task<List<UserDTO>> SearchUsersWithFriendStatusAsync(string keyword)
    {
        try
        {
            var currentUserId = GetUserId();

            // Gọi API tìm kiếm người dùng
            var response =
                await _apiResponse.GetTAsync<List<UserDTO>>(
                    $"api/user/search?keyword={Uri.EscapeDataString(keyword)}&isDeleted=false");

            if (response?.IsSuccess == true && response.Result != null)
            {
                var users = response.Result;

                // Nếu user đã đăng nhập, kiểm tra friend status
                if (currentUserId.HasValue)
                {
                    // Gọi API lấy danh sách bạn bè
                    var friendResponse =
                        await _apiResponse.GetTAsync<List<FriendDTO>>(
                            $"api/friend/Getlistfriends/{currentUserId.Value}");

                    if (friendResponse?.IsSuccess == true && friendResponse.Result != null)
                    {
                        var friends = friendResponse.Result;

                        // Đánh dấu friend status cho từng user
                        foreach (var user in users)
                        {
                            var friendRelation = friends.FirstOrDefault(f =>
                                (f.UserId1 == currentUserId.Value && f.UserId2 == user.UserId) ||
                                (f.UserId2 == currentUserId.Value && f.UserId1 == user.UserId));

                            if (friendRelation != null)
                            {
                                user.FriendStatus = friendRelation.Status; // "Accepted", "Pending", etc.
                                user.IsFriend = friendRelation.Status == "Accepted";
                            }
                            else
                            {
                                user.FriendStatus = "None";
                                user.IsFriend = false;
                            }
                        }
                    }
                }

                return users;
            }

            return new List<UserDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling user search API with friend status for keyword: {Keyword}", keyword);
            return new List<UserDTO>();
        }
    }

    private async Task<List<UserDTO>> SearchUsersAsync(string keyword)
    {
        try
        {
            // Gọi API tìm kiếm người dùng với tham số keyword
            var response =
                await _apiResponse.GetTAsync<List<UserDTO>>(
                    $"api/user/search?keyword={Uri.EscapeDataString(keyword)}&isDeleted=false");

            if (response != null && response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("User search API returned {Count} results", response.Result.Count);
                return response.Result;
            }

            _logger.LogWarning("User search API returned no results or failed: {Message}",
                response?.Message ?? "No response");
            return new List<UserDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling user search API for keyword: {Keyword}", keyword);
            return new List<UserDTO>();
        }
    }

    private async Task<List<PostViewModel>> SearchPostsAsync(string keyword)
    {
        try
        {
            // Gọi API tìm kiếm bài viết với tham số keyword và các filter cơ bản
            var queryParams = new List<string>
            {
                $"keyword={Uri.EscapeDataString(keyword)}",
                "isDeleted=false",
                "status=Active" // Chỉ lấy bài viết đang hoạt động
            };

            var queryString = string.Join("&", queryParams);
            var response = await _apiResponse.GetTAsync<List<PostViewModel>>($"api/post/search?{queryString}");

            if (response != null && response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Post search API returned {Count} results", response.Result.Count);
                return response.Result;
            }

            _logger.LogWarning("Post search API returned no results or failed: {Message}",
                response?.Message ?? "No response");
            return new List<PostViewModel>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling post search API for keyword: {Keyword}", keyword);
            return new List<PostViewModel>();
        }
    }

    [HttpGet("api/search/live")]
    public async Task<IActionResult> LiveSearch([FromQuery] string q)
    {
        // More strict validation
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return Ok(new
            {
                users = new List<object>(),
                posts = new List<object>(),
                message = "Query too short"
            });

        // Additional validation to prevent single character searches
        var trimmedQuery = q.Trim();
        if (trimmedQuery.Length == 1)
            return Ok(new
            {
                users = new List<object>(),
                posts = new List<object>(),
                message = "Please enter at least 2 characters"
            });

        try
        {
            // For live search, we'll limit results for performance
            var userSearchTask = SearchUsersAsync(trimmedQuery);
            var postSearchTask = SearchPostsAsync(trimmedQuery);

            await Task.WhenAll(userSearchTask, postSearchTask);

            var users = (userSearchTask.Result ?? new List<UserDTO>())
                .Take(5)
                .Select(u => new
                {
                    u.UserId,
                    u.Username,
                    u.FullName,
                    u.ProfilePicture,
                    u.IsAlumni
                }).ToList();

            var posts = (postSearchTask.Result ?? new List<PostViewModel>())
                .Take(3)
                .Select(p => new
                {
                    p.PostId,
                    Content = p.Content?.Length > 100 ? p.Content.Substring(0, 100) + "..." : p.Content,
                    p.UserId,
                    p.MediaUrl,
                    p.LikeCount,
                    p.CreatedAt,
                    UserName = "Unknown User"
                }).ToList();

            return Ok(new
            {
                users,
                posts,
                totalUsers = userSearchTask.Result?.Count ?? 0,
                totalPosts = postSearchTask.Result?.Count ?? 0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during live search for query: {Query}", q);
            return StatusCode(500, new
            {
                error = "An error occurred during search",
                message = ex.Message
            });
        }
    }

    [HttpGet("api/search/advanced")]
    public async Task<IActionResult> AdvancedSearch(
        [FromQuery] string? keyword,
        [FromQuery] string? userGender,
        [FromQuery] string? postStatus,
        [FromQuery] int? minLikeCount,
        [FromQuery] string? accessModifier = "Public")
    {
        try
        {
            var tasks = new List<Task>();
            var users = new List<UserDTO>();
            var posts = new List<PostDTO>();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var userTask = Task.Run(async () =>
                {
                    var queryParams = new List<string>
                    {
                        $"keyword={Uri.EscapeDataString(keyword)}",
                        "isDeleted=false"
                    };

                    if (!string.IsNullOrWhiteSpace(userGender))
                        queryParams.Add($"gender={Uri.EscapeDataString(userGender)}");

                    var response =
                        await _apiResponse.GetTAsync<List<UserDTO>>($"api/user/search?{string.Join("&", queryParams)}");
                    users = response?.Result ?? new List<UserDTO>();
                });

                var postTask = Task.Run(async () =>
                {
                    var queryParams = new List<string>
                    {
                        $"keyword={Uri.EscapeDataString(keyword)}",
                        "isDeleted=false"
                    };

                    if (!string.IsNullOrWhiteSpace(postStatus))
                        queryParams.Add($"status={Uri.EscapeDataString(postStatus)}");

                    if (minLikeCount.HasValue)
                        queryParams.Add($"minLikeCount={minLikeCount}");

                    if (!string.IsNullOrWhiteSpace(accessModifier))
                        queryParams.Add($"accessModifier={Uri.EscapeDataString(accessModifier)}");

                    var response =
                        await _apiResponse.GetTAsync<List<PostDTO>>($"api/post/search?{string.Join("&", queryParams)}");
                    posts = response?.Result?.OrderByDescending(p => p.CreatedAt).ToList() ?? new List<PostDTO>();
                });

                await Task.WhenAll(userTask, postTask);
            }

            return Ok(new
            {
                isSuccess = true,
                message = "Advanced search completed successfully",
                result = new
                {
                    users,
                    posts,
                    totalUsers = users.Count,
                    totalPosts = posts.Count
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during advanced search");
            return StatusCode(500, new
            {
                isSuccess = false,
                message = "An error occurred during advanced search",
                error = ex.Message
            });
        }
    }
}