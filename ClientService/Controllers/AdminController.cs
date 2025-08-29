using System.Net.Http.Headers;
using ClientService.DTO;
using ClientService.Models;
using ClientService.Services;
using ClientService.Services.CacheService;
using ClientService.Utils.ExceptionCustom;
using ClientService.Utils.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ClientService.Controllers;

public class AdminController : BaseController
{
    private readonly ApiService _apiService;

    public AdminController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _apiService = apiService;
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(long adminId)
    {
        try
        {
            var response = await _apiResponse.PostAsync<string>($"api/auth/reset_password/{adminId}");
            if (response == null || !response.IsSuccess)
            {
                _logger.LogError("Failed to reset password for admin ID {AdminId}: {Message}", adminId,
                    response?.Message);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response?.Message ?? "An error occurred while resetting the password.";
                return RedirectToAction("Staff", "Admin");
            }

            TempData["Success"] = "true";
            TempData["SuccessMessage"] =
                "Password reset successfully. A new password has been sent to the staff's email.";
            _logger.LogInformation("Password reset successfully for admin ID {AdminId}", adminId);
            return RedirectToAction("Staff", "Admin");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            ModelState.AddModelError(string.Empty, "Email is required.");
            return View();
        }

        try
        {
            var response =
                await _apiResponse.PostTAsyncNoHandle<string, string>("api/auth/recover_password_admin", email);

            if (response.IsSuccess)
            {
                _logger.LogInformation("Password reset link sent to email: {Email}", email);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] =
                    "If the email exists in our system, a password reset link has been sent to your inbox.";
                return View();
            }

            _logger.LogWarning("Failed to send password reset link for email: {Email}. Response: {Message}", email,
                response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to process your request. Please try again later.";
            return View();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while processing forgot password request for email: {Email}", email);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred. Please try again later.";
            return View();
        }
    }

    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginDTO loginDto)
    {
        try
        {
            if (!ModelState.IsValid) return View(loginDto);

            var response = await _apiResponse.LoginAsync<LoginDTO, string>("api/auth/admin_login", loginDto);

            if (response == null || !response.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "An unexpected error occurred.");
                return View(loginDto);
            }

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                Expires = DateTime.Now.AddHours(1),
                SameSite = SameSiteMode.Strict
            };
            Response.Cookies.Append("AuthToken", response.Result, cookieOptions);

            return RedirectToAction("Dashboard", "Admin");
        }
        catch (AccountLockedException e)
        {
            _logger.LogWarning(e, "Account locked: {message}", e.Message);
            return RedirectToAction("Locked", "Error");
        }
        catch (Exception e)
        {
            ModelState.AddModelError(string.Empty, "An error occurred while logging in.");
            return View(loginDto);
        }
    }

    public async Task<IActionResult> Dashboard()
    {
        try
        {
            ViewBag.ActivePage = "Dashboard";

            // Gọi API song song
            var userTask = _apiResponse.GetTAsync<List<UserDTO>>("api/user");
            var groupTask = _apiResponse.GetTAsync<List<GroupDTO>>("api/group");
            var postTask = _apiResponse.GetTAsync<List<PostDTO>>("api/post");
            var commentTask = _apiResponse.GetTAsync<List<CommentBasicInfo>>("api/comment");
            var documentTask = _apiResponse.GetTAsync<List<DocumentDTO>>("api/document");
            var eventTask = _apiResponse.GetTAsync<List<EventDTO>>("api/event");
            var findingPostTask = _apiResponse.GetTAsync<List<PartnerFindingPostDTO>>("api/PartnerFinding");
            var adminTask = _apiResponse.GetTAsync<List<AdminDTO>>("api/admin");
            var reportTask = _apiResponse.GetTAsync<List<ReportDTO>>("api/report");

            await Task.WhenAll(userTask, groupTask, postTask, commentTask, documentTask, eventTask, findingPostTask,
                adminTask, reportTask);

            // Lấy dữ liệu đã trả về
            var users = userTask.Result?.Result ?? new List<UserDTO>();
            var groups = groupTask.Result?.Result ?? new List<GroupDTO>();
            var posts = (postTask.Result?.Result ?? new List<PostDTO>()).OrderByDescending(p => p.CreatedAt).ToList();
            var comments = commentTask.Result?.Result ?? new List<CommentBasicInfo>();
            var documents = documentTask.Result?.Result ?? new List<DocumentDTO>();
            var events = eventTask.Result?.Result ?? new List<EventDTO>();
            var findingPosts = findingPostTask.Result?.Result ?? new List<PartnerFindingPostDTO>();
            var admins = adminTask.Result?.Result ?? new List<AdminDTO>();
            var reports = reportTask.Result?.Result ?? new List<ReportDTO>();

            // Thống kê nhanh
            ViewBag.StaffCount = admins.Count;
            ViewBag.UserStudentCount = users.Count(u => (bool)!u.IsAlumni);
            ViewBag.UserAlumniCount = users.Count(u => (bool)!u.IsAlumni);

            // Top 10 user hoạt động
            var topUsers = users
                .Select(u => new UserActivityStatsDTO
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    Email = u.Email,
                    PostCount = posts.Count(p => p.UserId == u.UserId),
                    DocumentCount = documents.Count(d => d.UserId == u.UserId),
                    LikeCount = posts.Where(p => p.UserId == u.UserId).Sum(p => p.LikeCount ?? 0),
                    CommentCount = comments.Count(c => c.UserId == u.UserId)
                })
                .OrderByDescending(u => u.TotalInteraction)
                .Take(10)
                .ToList();

            // Thống kê 7 ngày gần đây
            var today = DateTime.UtcNow.Date;
            var dailyOnlineStats = Enumerable.Range(0, 7)
                .Select(i =>
                {
                    var date = today.AddDays(-i);
                    return new DailyOnlineStatDTO
                    {
                        Date = date,
                        OnlineUserCount = users.Count(u =>
                            u.LoginAt.HasValue && u.LoginAt.Value <= date.AddDays(1) &&
                            (!u.LogoutAt.HasValue || u.LogoutAt.Value > date)),
                        PostCount = posts.Count(p => p.CreatedAt?.Date == date),
                        DocumentCount = documents.Count(d => d.CreatedAt?.Date == date)
                    };
                })
                .OrderByDescending(s => s.Date)
                .ToList();

            // Chuẩn bị DTO cho View
            var dashBoardDto = new DashBoardDTO
            {
                Users = users,
                Groups = groups,
                Posts = posts,
                Events = events,
                Staffs = admins,
                PartnerFindingPosts = findingPosts,
                Documents = documents,
                Reports = reports,
                TopActiveUsers = topUsers,
                DailyOnlineStats = dailyOnlineStats
            };

            return View(dashBoardDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while fetching dashboard data.");
            return RedirectToAction("Login");
        }
    }


    public async Task<IActionResult> Staff(
        string? keyword = null,
        bool? isDeleted = null,
        string? gender = null,
        DateOnly? dob = null,
        string? role = null,
        int page = 1,
        int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "StaffManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // ✅ Nếu không có bất kỳ filter nào, mặc định chỉ lấy user chưa bị xóa mềm
            var hasFilter =
                !string.IsNullOrEmpty(keyword) ||
                isDeleted.HasValue ||
                !string.IsNullOrEmpty(gender) ||
                dob.HasValue ||
                !string.IsNullOrEmpty(role); // ➕ bổ sung role vào điều kiện lọc

            if (!hasFilter) isDeleted = false;

            var queryParams = new List<string>
            {
                $"page={page}",
                $"limit={limit}"
            };

            if (!string.IsNullOrEmpty(keyword))
                queryParams.Add($"keyword={keyword}");

            if (isDeleted.HasValue)
                queryParams.Add($"isDeleted={isDeleted}");

            if (!string.IsNullOrEmpty(gender))
                queryParams.Add($"gender={gender}");

            if (dob.HasValue)
                queryParams.Add($"dob={dob.Value:yyyy-MM-dd}");

            if (!string.IsNullOrEmpty(role))
                queryParams.Add($"role={role}");

            var queryString = string.Join("&", queryParams);

            var responseStaff = await _apiResponse.GetTAsync<List<StaffDTO>>(
                $"api/Admin/pagination?{queryString}");

            if (responseStaff == null || !responseStaff.IsSuccess || responseStaff.Result == null)
            {
                _logger.LogError("Failed to fetch staffs: {Message}", responseStaff?.Message ?? "Unknown error.");
                return View(new StaffViewIndexDTO { UserId = userId });
            }

            return View(new StaffViewIndexDTO
            {
                UserId = userId,
                ListStaffs = responseStaff.Result,
                Pagination = responseStaff.Pagination,
                Keyword = keyword,
                IsDeleted = isDeleted,
                Gender = gender,
                DateOfBirth = dob,
                Role = role
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching staffs: {Message}", e.Message);
            return View(new StaffViewIndexDTO());
        }
    }


    private async Task PopulateStaffListForViewModel(StaffViewIndexDTO model, int page = 1, int limit = 5)
    {
        var userId = GetUserId();
        model.UserId = userId;

        var response = await _apiResponse.GetTAsync<List<StaffDTO>>(
            $"api/Admin/pagination?page={page}&limit={limit}");

        if (response != null && response.IsSuccess && response.Result != null)
        {
            model.ListStaffs = response.Result;
            model.Pagination = response.Pagination;
        }
        else
        {
            model.ListStaffs = new List<StaffDTO>();
            model.Pagination = new PaginationDTO();
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteStaff(StaffViewIndexDTO model)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            var staffId = model.AdminDTO?.AdminId ?? 0;
            var endpoint = $"api/Admin?staffId={staffId}";
            var result = await _apiResponse.DeleteAsync<string>(endpoint);

            if (result != null && result.IsSuccess)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = result.Message ?? "Staff deleted successfully!";
                return RedirectToAction("Staff", "Admin");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = result?.Message ?? "Failed to delete staff.";

            await PopulateStaffListForViewModel(model);
            return View("Staff", model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while deleting staff.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";

            await PopulateStaffListForViewModel(model);
            return View("Staff", model);
        }
    }

    public async Task<IActionResult> ReportMemberGroup(int page = 1, int limit = 5, string keyword = "")
{
    try
    {
        ViewBag.ActivePage = "ReportMemberGroup";
        ViewBag.Keyword = keyword;

        var userId = GetUserId();
        if (userId == 0) return RedirectToAction("Login", "Auth");

        // Lấy tất cả data nếu có search, hoặc paginated nếu không
        var queryParams = !string.IsNullOrWhiteSpace(keyword)
            ? "targetType=MemberGroup&page=1&limit=1000" // Lấy nhiều để filter
            : $"targetType=MemberGroup&page={page}&limit={limit}";

        var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>(
            $"api/report/reports/pagination?{queryParams}");

        if (responseReport?.Result == null) return View(new ReportViewIndexDTO { UserId = userId });

        var filteredResults = responseReport.Result;
        var totalCount = responseReport.Pagination?.TotalCount ?? 0;

        // Client-side filtering nếu có keyword
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            filteredResults = responseReport.Result
                .Where(r => r.Reason != null &&
                            r.Reason.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();

            totalCount = filteredResults.Count;

            // Manual pagination cho filtered results
            filteredResults = filteredResults
                .Skip((page - 1) * limit)
                .Take(limit)
                .ToList();
        }

        // Tạo custom pagination
        var customPagination = new PaginationDTO
        {
            Page = page,
            PageSize = limit,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / limit)
        };

        return View(new ReportViewIndexDTO
        {
            UserId = userId,
            ListReports = filteredResults,
            Pagination = customPagination
        });
    }
    catch (Exception e)
    {
        _logger.LogError("An error occurred while fetching member group reports: {Message}", e.Message);
        return View(new ReportViewIndexDTO());
    }
}


    public async Task<IActionResult> SearchReportMemberGroup(
       string? reason = null,
       string? status = null
   )
    {
        try
        {
            ViewBag.ActivePage = "ReportMemberGroup";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string khớp với API
            var queryParams = new List<string>();

            if (!string.IsNullOrEmpty(reason))
                queryParams.Add($"reason={Uri.EscapeDataString(reason)}");

            if (!string.IsNullOrEmpty(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            // targetType luôn là MemberGroup
            queryParams.Add("targetType=MemberGroup");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API
            var response = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/search{queryString}");

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search member group reports: {Message}", response?.Message ?? "Unknown error.");
                return View("ReportMemberGroup", new ReportViewIndexDTO { UserId = userId });
            }

            return View("ReportMemberGroup", new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = response.Result,
                Pagination = null // search không phân trang
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SearchReportMemberGroup");
            return View("ReportMemberGroup", new ReportViewIndexDTO
            {
                UserId = GetUserId(),
                ListReports = new List<ReportDTO>(),
                Pagination = null
            });
        }
    }



    public async Task<IActionResult> AccountStatistics()
    {
        try
        {
            ViewBag.ActivePage = "AccountStatistics";
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/user");
            var responseStaff = await _apiResponse.GetTAsync<List<AdminDTO>>("api/admin");
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>("api/report/user-reports");

            var users = responseUser.Result
                .Where(u => u.CreatedAt.HasValue
                            && u.CreatedAt.Value.Year == DateTime.Now.Year
                            && !u.IsDeleted.GetValueOrDefault())
                .ToList();

            var staffs = responseStaff.Result.ToList();
            var reports = responseReport.Result.ToList();
            var userReportCounts = reports
                .GroupBy(r => r.TargetId)
                .ToDictionary(g => g.Key, g => g.Count());

            var monthlyRegistrations = Enumerable.Range(1, 12)
                .Select(month => users.Count(u =>
                    u.CreatedAt!.Value.Month == month))
                .ToList();

            var alumniCount = users.Count(u => u.IsAlumni == true);
            var studentCount = users.Count(u => u.IsAlumni == false);

            var now = DateTime.Now;
            var activeUsers = users.Count(u => u.LoginAt.HasValue && (now - u.LoginAt.Value).TotalDays <= 30);
            var inactiveUsers = users.Count(u => u.LoginAt.HasValue && (now - u.LoginAt.Value).TotalDays > 30);

            ViewBag.UserActivityStats = new
            {
                Active = activeUsers,
                Inactive = inactiveUsers
            };

            var dashBoardDto = new DashBoardDTO
            {
                Users = users,
                Staffs = staffs,
                Reports = reports,
                MonthlyUserRegistrations = monthlyRegistrations,
                AlumniCount = alumniCount,
                StudentCount = studentCount,
                UserReportCounts = userReportCounts
            };
            return View(dashBoardDto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching dashboard data.");
            return RedirectToAction("Login");
        }
    }

    public async Task<IActionResult> Posts(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "PostManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responsePost = await _apiResponse.GetTAsync<List<PostDTO>>(
                $"api/Post/pagination?page={page}&limit={limit}");

            if (responsePost == null || !responsePost.IsSuccess || responsePost.Result == null)
            {
                _logger.LogError("Failed to fetch posts: {Message}", responsePost?.Message ?? "Unknown error.");
                return View(new PostViewIndexDTO { UserId = userId });
            }

            var pagination = responsePost.Pagination;

            return View(new PostViewIndexDTO
            {
                UserId = userId,
                ListPosts = responsePost.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching posts: {Message}", e.Message);
            return View(new PostViewIndexDTO());
        }
    }

    public async Task<IActionResult> ReportPost(int page = 1, int limit = 5, string keyword = "")
{
    try
    {
        ViewBag.ActivePage = "ReportPost";
        ViewBag.Keyword = keyword;

        var userId = GetUserId();
        if (userId == 0) return RedirectToAction("Login", "Auth");

        // Lấy tất cả data nếu có search, hoặc paginated nếu không
        var queryParams = !string.IsNullOrWhiteSpace(keyword)
            ? "targetType=Post&page=1&limit=1000" // Lấy nhiều để filter
            : $"targetType=Post&page={page}&limit={limit}";

        var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>(
            $"api/report/reports/pagination?{queryParams}");

        if (responseReport?.Result == null) 
        {
            return View(new ReportViewIndexDTO 
            { 
                UserId = userId,
                ListReports = new List<ReportDTO>() // ✅ avoid null
            });
        }

        var filteredResults = responseReport.Result;
        var totalCount = responseReport.Pagination?.TotalCount ?? 0;

        // Client-side filtering nếu có keyword
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            filteredResults = responseReport.Result
                .Where(r => r.Reason != null &&
                            r.Reason.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();

            totalCount = filteredResults.Count;

            // Manual pagination cho filtered results
            filteredResults = filteredResults
                .Skip((page - 1) * limit)
                .Take(limit)
                .ToList();
        }

        // Tạo custom pagination
        var customPagination = new PaginationDTO
        {
            Page = page,
            PageSize = limit,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / limit)
        };

        return View(new ReportViewIndexDTO
        {
            UserId = userId,
            ListReports = filteredResults ?? new List<ReportDTO>(), // ✅ ensure not null
            Pagination = customPagination
        });
    }
    catch (Exception e)
    {
        _logger.LogError("An error occurred while fetching post reports: {Message}", e.Message);
        return View(new ReportViewIndexDTO
        {
            ListReports = new List<ReportDTO>() // ✅ avoid null in catch block
        });
    }
}

    public async Task<IActionResult> SearchReportPost(
    string? reason = null,  
    string? status = null   
)
    {
        try
        {
            ViewBag.ActivePage = "ReportPost"; 
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string khớp với API
            var queryParams = new List<string>();

            if (!string.IsNullOrEmpty(reason))
                queryParams.Add($"reason={Uri.EscapeDataString(reason)}");

            if (!string.IsNullOrEmpty(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            // targetType luôn là Post
            queryParams.Add("targetType=Post");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API
            var response = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/search{queryString}");

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search post reports: {Message}", response?.Message ?? "Unknown error.");
                return View("ReportPost", new ReportViewIndexDTO { UserId = userId });
            }

            return View("ReportPost", new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = response.Result,
                Pagination = null // search không phân trang
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SearchReportPost");
            return View("ReportPost", new ReportViewIndexDTO
            {
                UserId = GetUserId(),
                ListReports = new List<ReportDTO>(),
                Pagination = null
            });
        }
    }


    public async Task<IActionResult> PostStatistics()
    {
        try
        {
            ViewBag.ActivePage = "PostStatistics";
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/user");
            var responsePost = await _apiResponse.GetTAsync<List<PostDTO>>("api/post");
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>("api/report/user-reports");
            var responseComment = await _apiResponse.GetTAsync<List<CommentBasicInfo>>("api/comment");

            var users = responseUser.Result
                .Where(u => u.CreatedAt.HasValue
                            && u.CreatedAt.Value.Year == DateTime.Now.Year
                            && !u.IsDeleted.GetValueOrDefault())
                .ToList();

            var reports = responseReport.Result.ToList();
            var posts = responsePost.Result.ToList();

            // Get posts this month count (not deleted)
            var postsThisMonthCount = posts
                .Where(p => p.CreatedAt.HasValue &&
                            p.CreatedAt.Value.Year == DateTime.Now.Year &&
                            p.CreatedAt.Value.Month == DateTime.Now.Month &&
                            !p.IsDeleted.GetValueOrDefault())
                .Count();

            var monthlyPostCounts = Enumerable.Range(1, 12)
                .Select(month => posts.Count(p =>
                    p.CreatedAt.HasValue &&
                    p.CreatedAt.Value.Year == DateTime.Now.Year &&
                    p.CreatedAt.Value.Month == month &&
                    !p.IsDeleted.GetValueOrDefault()
                ))
                .ToList();

            var popularPosts = posts
                .Where(p => !p.IsDeleted.GetValueOrDefault() && p.LikeCount.HasValue)
                .OrderByDescending(p => p.LikeCount)
                .Take(8)
                .ToList();

            var comments = responseComment?.Result ?? new List<CommentBasicInfo>();

            // Group by PostId to count comments
            var commentCountByPostId = comments
                .Where(c => c.IsDeleted != true)
                .GroupBy(c => c.PostId)
                .ToDictionary(g => g.Key, g => g.Count());

            foreach (var post in popularPosts)
                post.CommentCount = commentCountByPostId.ContainsKey(post.PostId)
                    ? commentCountByPostId[post.PostId]
                    : 0;

            var dashBoardDto = new DashBoardDTO
            {
                Users = users,
                Posts = posts,
                Reports = reports,
                MonthlyPostCounts = monthlyPostCounts,
                PostsThisMonthCount = postsThisMonthCount,
                MostPopularPosts = popularPosts
            };

            return View(dashBoardDto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching dashboard data.");
            return RedirectToAction("Login");
        }
    }

    public async Task<IActionResult> Comments(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "CommentManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responseComment = await _apiResponse.GetTAsync<List<CommentBasicInfo>>(
                $"api/Comment/pagination?page={page}&limit={limit}");

            if (responseComment == null || !responseComment.IsSuccess || responseComment.Result == null)
            {
                _logger.LogError("Failed to fetch comments: {Message}", responseComment?.Message ?? "Unknown error.");
                return View(new CommentViewIndexDTO { UserId = userId });
            }

            var pagination = responseComment.Pagination;

            return View(new CommentViewIndexDTO
            {
                UserId = userId,
                ListComments = responseComment.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching comments: {Message}", e.Message);
            return View(new CommentViewIndexDTO());
        }
    }

    public async Task<IActionResult> ReportComment(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "ReportComment";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/reports/pagination?targetType=Comment&page={page}&limit={limit}");

            if (responseReport == null || !responseReport.IsSuccess || responseReport.Result == null)
            {
                _logger.LogError("Failed to fetch comments: {Message}", responseReport?.Message ?? "Unknown error.");
                return View(new ReportViewIndexDTO
                {
                    UserId = userId,
                    ListReports = new List<ReportDTO>() // ✅ avoid null
                });
            }

            var pagination = responseReport.Pagination;

            return View(new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = responseReport.Result ?? new List<ReportDTO>(), // ✅ ensure not null
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching comment reports: {Message}", e.Message);
            return View(new ReportViewIndexDTO());
        }
    }



    public async Task<IActionResult> SearchReportComment(
    string? reason = null,
    string? status = null
)
    {
        try
        {
            ViewBag.ActivePage = "ReportComment"; // highlight menu đúng
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string khớp với API
            var queryParams = new List<string>();

            if (!string.IsNullOrEmpty(reason))
                queryParams.Add($"reason={Uri.EscapeDataString(reason)}");

            if (!string.IsNullOrEmpty(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            // targetType luôn là Comment
            queryParams.Add("targetType=Comment");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API
            var response = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/search{queryString}");

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search comment reports: {Message}", response?.Message ?? "Unknown error.");
                return View("ReportComment", new ReportViewIndexDTO { UserId = userId });
            }

            return View("ReportComment", new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = response.Result,
                Pagination = null // search không phân trang
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SearchReportComment");
            return View("ReportComment", new ReportViewIndexDTO
            {
                UserId = GetUserId(),
                ListReports = new List<ReportDTO>(),
                Pagination = null
            });
        }
    }


    public async Task<IActionResult> ReportGroup(int page = 1, int limit = 5, string keyword = "")
    {
        try
        {
            ViewBag.ActivePage = "ReportGroup";
            ViewBag.Keyword = keyword;

            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            // Lấy tất cả data nếu có search, hoặc paginated nếu không
            var queryParams = !string.IsNullOrWhiteSpace(keyword)
                ? "targetType=Group&page=1&limit=1000" // Lấy nhiều để filter
                : $"targetType=Group&page={page}&limit={limit}";

            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/reports/pagination?{queryParams}");

            if (responseReport?.Result == null) return View(new ReportViewIndexDTO { UserId = userId });

            var filteredResults = responseReport.Result;
            var totalCount = responseReport.Pagination?.TotalCount ?? 0;

            // Client-side filtering nếu có keyword
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filteredResults = responseReport.Result
                    .Where(r => r.Reason != null &&
                                r.Reason.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                totalCount = filteredResults.Count;

                // Manual pagination cho filtered results
                filteredResults = filteredResults
                    .Skip((page - 1) * limit)
                    .Take(limit)
                    .ToList();
            }

            // Tạo custom pagination
            var customPagination = new PaginationDTO
            {
                Page = page,
                PageSize = limit,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / limit)
            };

            return View(new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = filteredResults,
                Pagination = customPagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("Error: {Message}", e.Message);
            return View(new ReportViewIndexDTO());
        }
    }

    public async Task<IActionResult> SearchReportGroup(
    string? reason = null,
    string? status = null
)
    {
        try
        {
            ViewBag.ActivePage = "ReportGroup";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string khớp với API
            var queryParams = new List<string>();

            if (!string.IsNullOrEmpty(reason))
                queryParams.Add($"reason={Uri.EscapeDataString(reason)}");

            if (!string.IsNullOrEmpty(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            // targetType luôn là Group
            queryParams.Add("targetType=Group");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API
            var response = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/search{queryString}");

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search group reports: {Message}", response?.Message ?? "Unknown error.");
                return View("ReportGroup", new ReportViewIndexDTO { UserId = userId });
            }

            return View("ReportGroup", new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = response.Result,
                Pagination = null // search không phân trang
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SearchReportGroup");
            return View("ReportGroup", new ReportViewIndexDTO
            {
                UserId = GetUserId(),
                ListReports = new List<ReportDTO>(),
                Pagination = null
            });
        }
    }


    public async Task<IActionResult> GroupStatistics()
    {
        try
        {
            ViewBag.ActivePage = "GroupStatistics";
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/user");
            var responseGroup = await _apiResponse.GetTAsync<List<GroupDTO>>("api/group");
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>("api/report/group-reports");
            var responsePost = await _apiResponse.GetTAsync<List<PostDTO>>("api/post");
            var responseGroupMember = await _apiResponse.GetTAsync<List<GroupMemberDTO>>("api/groupmember");

            var users = responseUser.Result
                .Where(u => u.CreatedAt.HasValue
                            && u.CreatedAt.Value.Year == DateTime.Now.Year
                            && !u.IsDeleted.GetValueOrDefault())
                .ToList();

            var reports = responseReport.Result.ToList();
            var groups = responseGroup.Result.ToList();

            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            var groupsThisMonthCount = groups.Count(g =>
                g.CreatedAt.HasValue &&
                g.CreatedAt.Value.Month == currentMonth &&
                g.CreatedAt.Value.Year == currentYear &&
                !g.IsDeleted.GetValueOrDefault()
            );

            var monthlyGroupCounts = Enumerable.Range(1, 12)
                .Select(month => groups.Count(p =>
                    p.CreatedAt.HasValue &&
                    p.CreatedAt.Value.Year == DateTime.Now.Year &&
                    p.CreatedAt.Value.Month == month &&
                    !p.IsDeleted.GetValueOrDefault()
                ))
                .ToList();


            var monthlyRegistrations = Enumerable.Range(1, 12)
                .Select(month => users.Count(u =>
                    u.CreatedAt.HasValue &&
                    u.CreatedAt.Value.Year == DateTime.Now.Year &&
                    u.CreatedAt.Value.Month == month
                ))
                .ToList();
            var posts = responsePost.Result.ToList();
            var groupMembers = responseGroupMember.Result.ToList();

            var activeGroups = groups
                .Where(g => g.IsDeleted != true)
                .Select(g =>
                {
                    var postCount = posts.Count(p =>
                        p.GroupId == g.GroupId &&
                        p.CreatedAt.HasValue &&
                        p.CreatedAt.Value.Month == currentMonth &&
                        p.CreatedAt.Value.Year == currentYear);

                    var memberCount = groupMembers.Count(m => m.GroupId == g.GroupId);

                    var adminName = users.FirstOrDefault(u => u.UserId == g.CreatedBy)?.FullName ?? "Không rõ";

                    return new ActiveGroupStatDTO
                    {
                        GroupName = g.Name,
                        AdminName = adminName,
                        PostCount = postCount,
                        MemberCount = memberCount
                    };
                })
                .OrderByDescending(x => x.PostCount + x.MemberCount * 0.5)
                .Take(5)
                .ToList();


            var dashBoardDto = new DashBoardDTO
            {
                Users = users,
                Groups = groups,
                Reports = reports,
                MostActiveGroups = activeGroups,
                MonthlyGroupCounts = monthlyGroupCounts,
                MonthlyUserRegistrations = monthlyRegistrations,
                GroupsThisMonthCount = groupsThisMonthCount
            };
            return View(dashBoardDto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching dashboard data.");
            return RedirectToAction("Login");
        }
    }


    public async Task<IActionResult> ReportDocument(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "ReportDocument";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/reports/pagination?targetType=Document&page={page}&limit={limit}");

            if (responseReport == null || !responseReport.IsSuccess || responseReport.Result == null)
            {
                _logger.LogError("Failed to fetch comments: {Message}", responseReport?.Message ?? "Unknown error.");
                return View(new ReportViewIndexDTO
                {
                    UserId = userId,
                    ListReports = new List<ReportDTO>() // ✅ avoid null
                });
            }

            var pagination = responseReport.Pagination;

            return View(new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = responseReport.Result ?? new List<ReportDTO>(), // ✅ ensure not null
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching document reports: {Message}", e.Message);
            return View(new ReportViewIndexDTO());
        }
    }

    public async Task<IActionResult> SearchReportDocument(
    string? reason = null,
    string? status = null
)
    {
        try
        {
            ViewBag.ActivePage = "ReportDocument";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string để gọi API
            var queryParams = new List<string>();

            if (!string.IsNullOrEmpty(reason))
                queryParams.Add($"reason={Uri.EscapeDataString(reason)}");

            if (!string.IsNullOrEmpty(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            // targetType luôn là Document
            queryParams.Add("targetType=Document");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API /report/search
            var response = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/search{queryString}");

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search document reports: {Message}", response?.Message ?? "Unknown error.");
                return View("ReportDocument", new ReportViewIndexDTO { UserId = userId });
            }

            return View("ReportDocument", new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = response.Result,
                Pagination = null // search không phân trang
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SearchReportDocument");
            return View("ReportDocument", new ReportViewIndexDTO
            {
                UserId = GetUserId(),
                ListReports = new List<ReportDTO>(),
                Pagination = null
            });
        }
    }


    public async Task<IActionResult> DocumentStatistics()
    {
        try
        {
            ViewBag.ActivePage = "DocumentStatistics";
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/user");
            var responseDocument = await _apiResponse.GetTAsync<List<DocumentDTO>>("api/document");
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>("api/report/document-reports");


            var users = responseUser.Result
                .Where(u => u.CreatedAt.HasValue
                            && u.CreatedAt.Value.Year == DateTime.Now.Year
                            && !u.IsDeleted.GetValueOrDefault())
                .ToList();
            var reports = responseReport.Result.ToList();

            var documents = responseDocument.Result
                .Where(d => d.IsDeleted == false || d.IsDeleted == null)
                .ToList();

            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            var documentsThisMonthCount = documents.Count(g =>
                g.CreatedAt.HasValue &&
                g.CreatedAt.Value.Month == currentMonth &&
                g.CreatedAt.Value.Year == currentYear &&
                !g.IsDeleted.GetValueOrDefault()
            );

            var monthlyDocumentCounts = Enumerable.Range(1, 12)
                .Select(month => documents.Count(p =>
                    p.CreatedAt.HasValue &&
                    p.CreatedAt.Value.Year == DateTime.Now.Year &&
                    p.CreatedAt.Value.Month == month &&
                    !p.IsDeleted.GetValueOrDefault()
                ))
                .ToList();


            var fileTypeStats = documents
                .GroupBy(d => d.FileType)
                .ToDictionary(g => g.Key, g => g.Count());

            var subjectStats = documents
                .Where(d => !string.IsNullOrEmpty(d.SubjectName))
                .GroupBy(d => d.SubjectName)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .ToDictionary(g => g.Key, g => g.Count());

            var enrichedDocuments = documents
                .Where(d => d.CreatedAt.HasValue)
                .OrderByDescending(d => d.CreatedAt)
                .Select(d =>
                {
                    var user = users.FirstOrDefault(u => u.UserId == d.CreatedBy);
                    d.UserFullName = user?.FullName ?? "Unknown";
                    d.UserEmail = user?.Email ?? "Unknown";
                    d.UserProfilePicture = user?.ProfilePicture ?? "/img/avatar_main.jpg";
                    return d;
                })
                .ToList();


            var dashBoardDto = new DashBoardDTO
            {
                Users = users,
                Reports = reports,
                Documents = enrichedDocuments,
                FileTypeStatistics = fileTypeStats,
                SubjectDocumentStats = subjectStats,
                MonthlyDocumentCounts = monthlyDocumentCounts,
                DocumentsThisMonthCount = documentsThisMonthCount
            };
            return View(dashBoardDto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching dashboard data.");
            return RedirectToAction("Login");
        }
    }

    public async Task<IActionResult> EventStatistics()
    {
        try
        {
            ViewBag.ActivePage = "EventStatistics";
            // Call API to get all events
            var responseEvent = await _apiResponse.GetTAsync<List<EventDTO>>("api/event");

            // Call API to get all event participants
            var responseEventMembers = await _apiResponse.GetTAsync<List<EventMemberDTO>>("api/eventmember");


            var events = responseEvent.Result.ToList();
            var eventMembers = responseEventMembers.Result.ToList();

            foreach (var ev in events)
                ev.ParticipantCount = eventMembers
                    .Count(em => em.EventId == ev.EventId && !em.IsDelete);

            var mostPopularEvents = events
                .OrderByDescending(e => e.ParticipantCount)
                .Take(8)
                .ToList();

            // Gọi API feedback/event/{eventId} để lấy AverageRating cho từng event
            foreach (var ev in mostPopularEvents)
                try
                {
                    var feedbackResponse =
                        await _apiResponse.GetTAsync<FeedbackListResponse>($"api/feedback/event/{ev.EventId}");
                    if (feedbackResponse != null && feedbackResponse.IsSuccess && feedbackResponse.Result != null)
                        ev.AverageRating = feedbackResponse.Result.AverageRating;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Lỗi khi lấy đánh giá cho sự kiện {ev.EventId}");
                    ev.AverageRating = null;
                }


            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            // Calculate number of events this month
            var eventsThisMonthCount = events.Count(e =>
                e.CreateAt.HasValue &&
                e.CreateAt.Value.Month == currentMonth &&
                e.CreateAt.Value.Year == currentYear &&
                !e.IsDelete
            );

            // Calculate number of participants by month in current year
            var monthlyParticipantCounts = Enumerable.Range(1, 12).Select(month =>
                eventMembers.Count(em =>
                    em.CreateAt.HasValue &&
                    em.CreateAt.Value.Month == month &&
                    em.CreateAt.Value.Year == currentYear &&
                    !em.IsDelete
                )
            ).ToList();

            // Lấy 5 sự kiện mới nhất (CreateAt mới nhất, chưa bị xoá)
            var newestEvents = events
                .Where(e => e.CreateAt.HasValue && !e.IsDelete)
                .OrderByDescending(e => e.CreateAt.Value)
                .Take(8)
                .ToList();

            // Lấy 5 sự kiện sắp diễn ra (bắt đầu trong tương lai, chưa bị xóa)
            var upcomingEvents = events
                .Where(e => e.StartDate.HasValue && e.StartDate.Value > DateTime.Now && !e.IsDelete &&
                            e.Status != "Pending")
                .OrderBy(e => e.StartDate)
                .Take(10)
                .ToList();

            // Create Dashboard DTO object to pass to View
            var dashBoardDto = new DashBoardDTO
            {
                Events = events,
                EventsThisMonthCount = eventsThisMonthCount,
                MonthlyEventParticipantCounts = monthlyParticipantCounts,
                MostPopularEvents = mostPopularEvents,
                NewestEvents = newestEvents,
                UpcomingEvents = upcomingEvents
            };

            return View(dashBoardDto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching event statistics.");
            return RedirectToAction("Login");
        }
    }

    public async Task<IActionResult> Partner(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "PartnerManagement";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responsePartnerFinding = await _apiResponse.GetTAsync<List<PartnerFindingPostDTO>>(
                $"api/PartnerFinding/pagination?page={page}&limit={limit}");

            if (responsePartnerFinding == null || !responsePartnerFinding.IsSuccess ||
                responsePartnerFinding.Result == null)
            {
                _logger.LogError("Failed to fetch partner finding posts: {Message}",
                    responsePartnerFinding?.Message ?? "Unknown error.");
                return View(new PartnerFindingViewIndexDTO { UserId = userId });
            }

            var pagination = responsePartnerFinding.Pagination;

            return View(new PartnerFindingViewIndexDTO
            {
                UserId = userId,
                ListPartnerFindingPosts = responsePartnerFinding.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching partner finding posts: {Message}", e.Message);
            return View(new PartnerFindingViewIndexDTO());
        }
    }

    public async Task<IActionResult> PartnerStatistics()
    {
        try
        {
            ViewBag.ActivePage = "PartnerStatistics";
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/user");
            var responsePartnerPost = await _apiResponse.GetTAsync<List<PartnerFindingPostDTO>>("api/PartnerFinding");

            var users = responseUser.Result
                .Where(u => u.CreatedAt.HasValue
                            && u.CreatedAt.Value.Year == DateTime.Now.Year
                            && !u.IsDeleted.GetValueOrDefault())
                .ToList();

            var partnerPosts = responsePartnerPost.Result.ToList();

            // Get posts this month count (not deleted)
            var postsThisMonthCount = partnerPosts
                .Where(p => p.CreatedAt.HasValue &&
                            p.CreatedAt.Value.Year == DateTime.Now.Year &&
                            p.CreatedAt.Value.Month == DateTime.Now.Month &&
                            !p.IsDeleted.GetValueOrDefault())
                .Count();

            var monthlyPartnerPostCounts = Enumerable.Range(1, 12)
                .Select(month => partnerPosts.Count(p =>
                    p.CreatedAt.HasValue &&
                    p.CreatedAt.Value.Year == DateTime.Now.Year &&
                    p.CreatedAt.Value.Month == month &&
                    !p.IsDeleted.GetValueOrDefault()
                ))
                .ToList();

            var popularPosts = partnerPosts
                .Where(p => p.CreatedAt.HasValue)
                .OrderByDescending(p => p.CreatedAt) // hoặc theo logic khác như lượt xem
                .Take(8)
                .Select(p =>
                {
                    var user = users.FirstOrDefault(u => u.UserId == p.CreatedBy); // đảm bảo UserDTO có UserId
                    p.UserFullName = user?.FullName ?? "Unknown"; // gán tên vào DTO
                    return p;
                })
                .ToList();


            var dashBoardDto = new DashBoardDTO
            {
                Users = users,
                PartnerFindingPosts = partnerPosts,
                MonthlyPartnerPostCounts = monthlyPartnerPostCounts,
                PostsThisMonthCount = postsThisMonthCount,
                MostPopularPartnerPosts = popularPosts
            };

            return View(dashBoardDto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching dashboard data.");
            return RedirectToAction("Login");
        }
    }


    public async Task<IActionResult> SearchPostsClient(
        string? keyword,
        long? userId,
        long? groupId,
        int? minLikeCount,
        string? accessModifier,
        string? status,
        bool? isDeleted = false
    )
    {
        try
        {
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword)) queryParams.Add($"keyword={Uri.EscapeDataString(keyword)}");
            if (userId.HasValue) queryParams.Add($"userId={userId.Value}");
            if (groupId.HasValue) queryParams.Add($"groupId={groupId.Value}");
            if (minLikeCount.HasValue) queryParams.Add($"minLikeCount={minLikeCount.Value}");
            if (!string.IsNullOrWhiteSpace(accessModifier)) queryParams.Add($"accessModifier={accessModifier}");
            if (!string.IsNullOrWhiteSpace(status)) queryParams.Add($"status={status}");
            if (isDeleted.HasValue) queryParams.Add($"isDeleted={isDeleted.Value.ToString().ToLower()}");

            var query = string.Join("&", queryParams);
            var url = $"api/Post/search?{query}";

            // Note: call as List<PostDTO> because API returns that way
            var response = await _apiResponse.GetTAsync<List<PostDTO>>(url);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Posts not found. Error: {Message}", response?.Message ?? "Unknown");

                ViewBag.ErrorMessage = response?.Message ?? "Unable to load data.";
                return View("Posts", new PostViewIndexDTO()); // Return empty view
            }

            // ✅ Merge results from API into required ViewModel
            var viewModel = new PostViewIndexDTO
            {
                ListPosts = response.Result,
                UserId = userId.HasValue ? (int)userId.Value : 0,
                Pagination = new PaginationDTO
                {
                    Page = 1, // if pagination exists then get from query string
                    TotalPages = 1
                }
            };

            return View("Posts", viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when calling post search API from client.");

            return View("Posts", new PostViewIndexDTO());
        }
    }

    [HttpGet]
    public async Task<IActionResult> SearchComments(
        long? postId,
        long? userId,
        string? status,
        int? minLikeCount,
        bool? isDeleted = false,
        string? keyword = null,
        int page = 1,
        int limit = 10)
    {
        try
        {
            var queryParams = new List<string>();
            if (postId.HasValue) queryParams.Add($"postId={postId.Value}");
            if (userId.HasValue) queryParams.Add($"userId={userId.Value}");
            if (!string.IsNullOrWhiteSpace(status)) queryParams.Add($"status={status}");
            if (minLikeCount.HasValue) queryParams.Add($"minLikeCount={minLikeCount.Value}");
            if (isDeleted.HasValue) queryParams.Add($"isDeleted={isDeleted.Value.ToString().ToLower()}");
            queryParams.Add($"page={page}");
            queryParams.Add($"limit={limit}");

            if (!string.IsNullOrWhiteSpace(keyword))
                queryParams.Add($"keyword={Uri.EscapeDataString(keyword)}");

            var query = string.Join("&", queryParams);
            var url = $"api/Comment/search?{query}";

            var response = await _apiResponse.GetTAsync<List<CommentBasicInfo>>(url);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogWarning("No matching comments found.");
                ViewBag.ErrorMessage = response?.Message ?? "Unable to get comment data.";
                return View("Comments", new CommentViewIndexDTO
                {
                    ListComments = new List<CommentBasicInfo>(),
                    Pagination = new PaginationDTO { Page = page, TotalPages = 1 }
                });
            }

            var commentBasicInfos = response.Result.Select(dto => new CommentBasicInfo
            {
                CommentId = dto.CommentId,
                Content = dto.Content ?? "",
                UserId = dto.UserId,
                CreatedAt = dto.CreatedAt,
                IsDeleted = dto.IsDeleted,
                PostId = dto.PostId,
                LikeCount = dto.LikeCount,
                Status = dto.Status,
                UserFullName = dto.UserFullName ?? "",
                UserProfilePicture = dto.UserProfilePicture ?? "",
                UserEmail = dto.UserEmail ?? ""
            }).ToList();

            // ✅ ADD this line to fix "pagination does not exist" error
            var pagination = new PaginationDTO
            {
                Page = page,
                TotalPages = 1 // replace with actual data if available
            };

            return View("Comments", new CommentViewIndexDTO
            {
                ListComments = commentBasicInfos,
                Pagination = pagination
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when calling comment search API.");
            ViewBag.ErrorMessage = "An error occurred while loading comments.";
            return View("Comments", new CommentViewIndexDTO
            {
                ListComments = new List<CommentBasicInfo>(),
                Pagination = new PaginationDTO { Page = page, TotalPages = 1 }
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> SearchStaff(
        string? keyword,
        string? role,
        string? gender,
        string? location,
        DateTime? dateOfBirth,
        bool? isActive,
        int page = 1,
        int limit = 10)
    {
        try
        {
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword)) queryParams.Add($"keyword={Uri.EscapeDataString(keyword)}");
            if (!string.IsNullOrWhiteSpace(role)) queryParams.Add($"role={Uri.EscapeDataString(role)}");
            if (!string.IsNullOrWhiteSpace(gender)) queryParams.Add($"gender={Uri.EscapeDataString(gender)}");
            if (!string.IsNullOrWhiteSpace(location)) queryParams.Add($"location={Uri.EscapeDataString(location)}");
            if (dateOfBirth.HasValue) queryParams.Add($"dateOfBirth={dateOfBirth.Value:yyyy-MM-dd}");
            if (isActive.HasValue) queryParams.Add($"isActive={isActive.Value.ToString().ToLower()}");

            queryParams.Add($"page={page}");
            queryParams.Add($"limit={limit}");

            var query = string.Join("&", queryParams);
            var url = $"api/admin/search?{query}";

            var response = await _apiResponse.GetTAsync<List<StaffDTO>>(url);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogWarning("No matching staff found.");
                ViewBag.ErrorMessage = response?.Message ?? "Unable to get staff data.";
                return View("Staff", new StaffViewIndexDTO
                {
                    ListStaffs = new List<StaffDTO>(),
                    Pagination = new PaginationDTO { Page = page, TotalPages = 1 }
                });
            }

            return View("Staff", new StaffViewIndexDTO
            {
                ListStaffs = response.Result,
                Pagination = new PaginationDTO
                {
                    Page = page
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when calling staff search API.");
            ViewBag.ErrorMessage = "An error occurred while loading staff list.";
            return View("Staff", new StaffViewIndexDTO
            {
                ListStaffs = new List<StaffDTO>(),
                Pagination = new PaginationDTO { Page = page, TotalPages = 1 }
            });
        }
    }

    public async Task<IActionResult> SearchReportAccount(
    string? reason = null,   // đổi từ keyword thành reason
    string? status = null    // đổi từ loc thành status
)
    {
        try
        {
            ViewBag.ActivePage = "ReportAccount";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Build query string khớp với API
            var queryParams = new List<string>();

            if (!string.IsNullOrEmpty(reason))
                queryParams.Add($"reason={Uri.EscapeDataString(reason)}");

            if (!string.IsNullOrEmpty(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            // targetType luôn là User
            queryParams.Add("targetType=User");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            // Gọi API
            var response = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/search{queryString}");

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search reports: {Message}", response?.Message ?? "Unknown error.");
                return View("ReportAccount", new ReportViewIndexDTO { UserId = userId });
            }

            return View("ReportAccount", new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = response.Result,
                Pagination = null // search không phân trang
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SearchReportAccount");
            return View("ReportAccount", new ReportViewIndexDTO
            {
                UserId = GetUserId(),
                ListReports = new List<ReportDTO>(),
                Pagination = null
            });
        }
    }





    public async Task<IActionResult> ReportAccount(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "ReportAccount";
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            // Call paginated API with page and limit
            var responseReport = await _apiResponse.GetTAsync<List<ReportDTO>>(
                $"api/report/reports/pagination?targetType=User&page={page}&limit={limit}");

            if (responseReport == null || !responseReport.IsSuccess || responseReport.Result == null)
            {
                _logger.LogError("Failed to fetch users: {Message}", responseReport?.Message ?? "Unknown error.");
                return View(new ReportViewIndexDTO { UserId = userId });
            }

            var pagination = responseReport.Pagination;

            return View(new ReportViewIndexDTO
            {
                UserId = userId,
                ListReports = responseReport.Result,
                Pagination = pagination
            });
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching users: {Message}", e.Message);
            return View(new ReportViewIndexDTO());
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeletePost(long id)
    {
        var adminId = GetUserId();
        if (adminId == null)
        {
            TempData["Error"] = "You are not logged in or do not have permission.";
            return RedirectToAction("Posts", "Admin");
        }

        try
        {
            // Option 1: Use DeleteJsonAsync to send DELETE request and receive JSON response
            var response = await _apiService.DeleteJsonAsync<ResponseDTO<object>>($"api/post/admin/{id}");

            if (response != null && response.IsSuccess)
                TempData["Success"] = "Post deleted successfully.";
            else
                TempData["Error"] = response?.Message ?? "Failed to delete post.";

            // Option 2: Use DeleteAsync (only returns bool)
            // var success = await _apiService.DeleteAsync($"api/post/admin/{id}");
            // if (success)
            // {
            //     TempData["Success"] = "Post deleted successfully.";
            // }
            // else
            // {
            //     TempData["Error"] = "Failed to delete post.";
            // }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when calling API to soft delete post.");
            TempData["Error"] = "System error when deleting post.";
        }

        return RedirectToAction("Posts", "Admin");
    }

    [HttpGet]
    public async Task<IActionResult> EditAsAdmin(long id)
    {
        var adminId = GetUserId();
        if (adminId == null)
            return RedirectToAction("Login", "Auth");

        try
        {
            // Call API to get post information - using GetTAsync instead of GetAsync
            var response = await _apiResponse.GetTAsync<PostViewModel>($"api/post/{id}");
            if (response == null || !response.IsSuccess)
            {
                TempData["Error"] = "Post not found.";
                return RedirectToAction("Posts");
            }

            // Map to ViewModel to display form - using response.Result
            var model = new AdminEditPostDTO
            {
                PostId = response.Result.PostId,
                Content = response.Result.Content,
                CustomContent = response.Result.CustomContent,
                AccessModifier = response.Result.AccessModifier,
                Status = response.Result.Status // Add this line
            };

            return View(model); // Return View (Views/Admin/EditAsAdmin.cshtml)
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when getting post for editing (Admin)");
            TempData["Error"] = "A system error occurred.";
            return RedirectToAction("Posts");
        }
    }


    [HttpPut]
    public async Task<IActionResult> EditAsAdmin([FromBody] AdminEditPostDTO model)
    {
        var adminId = GetUserId();
        if (adminId == null)
            return Json(new { success = false, message = "Not logged in" });

        if (!ModelState.IsValid)
        {
            var errors = ModelState.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray()
            );
            return Json(new { success = false, errors });
        }

        try
        {
            var editDto = new AdminEditPostDTO
            {
                PostId = model.PostId,
                Content = model.Content,
                CustomContent = model.CustomContent,
                AccessModifier = model.AccessModifier,
                Status = model.Status // ✅ Add Status
            };

            var response = await _apiResponse.PutTAsync<AdminEditPostDTO, PostViewModel>(
                "api/post/admin/edit", editDto);

            if (response.IsSuccess && response.Result != null)
            {
                // ✅ Set TempData as requested
                TempData["Success"] = response.Message ?? "Admin has successfully updated the post";
                TempData["SuccessMessage"] = "Post updated successfully!";
                TempData["RedirectUrl"] = Url.Action("Posts", "Admin");

                // ✅ Return JSON with success information
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Admin has successfully updated the post",
                    successMessage = "Post updated successfully!",
                    redirectUrl = Url.Action("Posts", "Admin")
                });
            }

            return Json(new
            {
                success = false,
                message = response.Message ?? "Update failed"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin error when updating post");
            return Json(new
            {
                success = false,
                message = $"System error: {ex.Message}"
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Profile(int? id)
    {
        try
        {
            ViewBag.ActivePage = "Dashboard";
            var currentUserId = GetUserId();
            ViewBag.CurrentUserId = currentUserId;
            var adminId = id.HasValue && id != currentUserId ? id.Value : currentUserId;

            // ✅ THÊM: Set CanEdit ViewBag
            ViewBag.CanEdit = adminId == currentUserId;

            var response = await _apiResponse.GetTAsync<StaffDTO>($"api/Admin/{adminId}");
            if (response.IsSuccess && response.Result != null)
                return View(response.Result);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Staff not found.";
            return RedirectToAction("Staff", "Admin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving staff details.");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("Staff", "Admin");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(StaffDTO model)
    {
        try
        {
            var currentUserId = GetUserId();
            ViewBag.CurrentUserId = currentUserId;

            ViewBag.CanEdit = model.AdminId == currentUserId;
            ViewBag.ActivePage = "Dashboard";

            // Security check: Only allow editing own profile
            if (model.AdminId != currentUserId)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You can only edit your own profile.";
                return RedirectToAction("Profile", new { id = model.AdminId });
            }

            var isValid = ValidationHelper.ValidateModel(model, ModelState);

            if (!isValid) return View("Profile", model);

            // Create multipart form data content
            var formData = new MultipartFormDataContent();

            // Add all required fields
            formData.Add(new StringContent(model.AdminId.ToString()), "AdminId");
            formData.Add(new StringContent(model.FullName ?? ""), "FullName");
            formData.Add(new StringContent(model.Username ?? ""), "Username");
            formData.Add(new StringContent(model.Password ?? ""), "Password");
            formData.Add(new StringContent(model.ConfirmPassword ?? ""), "ConfirmPassword");
            formData.Add(new StringContent(model.Email ?? ""), "Email");
            formData.Add(new StringContent(model.PhoneNumber ?? ""), "PhoneNumber");
            formData.Add(new StringContent(model.DateOfBirth?.ToString("yyyy-MM-dd") ?? ""), "DateOfBirth");
            formData.Add(new StringContent(model.Gender ?? ""), "Gender");
            formData.Add(new StringContent(model.Location ?? ""), "Location");
            formData.Add(new StringContent(model.Role ?? ""), "Role");
            formData.Add(new StringContent(model.Permissions ?? ""), "Permissions");
            formData.Add(new StringContent(model.IsActive.ToString().ToLower()), "IsActive");
            formData.Add(new StringContent(model.ProfilePicture ?? ""), "ProfilePicture");

            // Add timestamps
            formData.Add(new StringContent(model.CreatedAt?.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") ?? ""), "CreatedAt");
            formData.Add(new StringContent(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")), "UpdatedAt");
            formData.Add(new StringContent(model.LastLogin?.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") ?? ""), "LastLogin");

            // Add file if provided - DON'T use 'using' statement here
            if (model.File != null && model.File.Length > 0)
            {
                var fileContent = new StreamContent(model.File.OpenReadStream());
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(model.File.ContentType);
                formData.Add(fileContent, "File", model.File.FileName);
            }

            try
            {
                // Call API using PutFileAsync
                var response = await _apiResponse.PutFileAsync<MultipartFormDataContent, StaffDTO>(
                    "api/Admin/update_staff", formData);

                if (response.IsSuccess)
                {
                    TempData["Success"] = "true";
                    TempData["SuccessMessage"] = "Profile updated successfully.";
                    return RedirectToAction("Profile", new { id = model.AdminId });
                }
                else
                {
                    ModelState.AddModelError("", $"Update failed: {response.Message ?? "An unknown error occurred."}");
                    return View("Profile", model);
                }
            }
            finally
            {
                formData?.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating profile for AdminId: {AdminId}", model.AdminId);
            ModelState.AddModelError("", "An unexpected error occurred while updating profile.");
            return View("Profile", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
    {
        try
        {
            var adminId = GetUserId();
            if (adminId == 0)
                return RedirectToAction("Login", "Admin");

            // Input validation
            if (string.IsNullOrWhiteSpace(oldPassword))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Current password is required.";
                return RedirectToAction("Profile");
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "New password is required.";
                return RedirectToAction("Profile");
            }

            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Confirm password is required.";
                return RedirectToAction("Profile");
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "New password and confirm password do not match.";
                return RedirectToAction("Profile");
            }

            if (oldPassword == newPassword)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "New password must be different from current password.";
                return RedirectToAction("Profile");
            }

            // Get current admin to verify old password
            var response = await _apiResponse.GetTAsync<StaffDTO>($"api/Admin/{adminId}");

            if (!response.IsSuccess || response.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Unable to verify current password.";
                return RedirectToAction("Profile");
            }

            // Update password
            var responseUpdate = await _apiResponse.PutTAsync<string, string>("api/Admin/change_password", newPassword);

            if (responseUpdate.IsSuccess)
            {
                _logger.LogInformation("Successfully changed password for admin ID: {AdminId}", adminId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Password has been changed successfully!";
                return RedirectToAction("Profile");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = responseUpdate.Message ?? "Failed to change password.";
            _logger.LogWarning("Failed to change password for admin ID: {AdminId}. Error: {ErrorMessage}", adminId,
                responseUpdate.Message);
            return RedirectToAction("Profile");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while changing password for admin ID: {AdminId}", GetUserId());
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while changing password.";
            return RedirectToAction("Profile");
        }
    }
}