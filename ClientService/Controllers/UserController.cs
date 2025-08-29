using System.Net.Http.Headers;
using ClientService.DTO;
using ClientService.Models;
using ClientService.Services;
using ClientService.Services.CacheService;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class UserController : BaseController
{
    public UserController(
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
    }

    protected UserViewModel CurrentUser => GetCurrentUserFromToken();

    [HttpGet]
    public async Task<IActionResult> DetailAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "UserManagement";
            var response = await _apiResponse.GetTAsync<UserDTO>($"api/User/profile/{id}");
            // Giả sử UserDTO có property CampusId
            var campusResponse = await _apiResponse.GetTAsync<CampusDTO>($"api/Campus/{response.Result.CampusId}");

            if (!campusResponse.IsSuccess || campusResponse.Result == null)
                ViewBag.CampusName = "Unknown Campus";
            else
                ViewBag.CampusName = campusResponse.Result.CampusName;

            if (!response.IsSuccess || response.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response.Message ?? "User not found.";
                return RedirectToAction("IndexAdmin", "User");
            }

            return View(response.Result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred in DetailAdmin");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("IndexAdmin", "User");
        }
    }

    [HttpGet]
    public async Task<IActionResult> ExportToExcel(int id)
    {
        ViewBag.ActivePage = "UserManagement";
        var response = await _apiResponse.GetTAsync<UserDTO>($"api/User/profile/{id}");
        if (response == null || response.Result == null) return NotFound();

        var user = response.Result;

        // Gọi thêm Campus nếu có
        CampusDTO? campus = null;
        if (user.CampusId.HasValue)
        {
            var campusResponse = await _apiResponse.GetTAsync<CampusDTO>($"api/Campus/{user.CampusId}");
            campus = campusResponse?.Result;
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("User Information");

        // Header
        worksheet.Cell("A1").Value = "Field";
        worksheet.Cell("B1").Value = "Value";
        worksheet.Range("A1:B1").Style.Font.Bold = true;
        worksheet.Range("A1:B1").Style.Fill.BackgroundColor = XLColor.LightSteelBlue;
        worksheet.Columns("A:B").AdjustToContents();
        worksheet.Column(1).Width = Math.Max(worksheet.Column(1).Width, 25);
        worksheet.Column(2).Width = Math.Max(worksheet.Column(2).Width, 80);

        // Dữ liệu
        var data = new List<(string Field, string? Value)>
        {
            ("User ID", user.UserId.ToString()),
            ("Full Name", user.FullName),
            ("Username", user.Username),
            ("Email", user.Email),
            ("Phone Number", user.PhoneNumber),
            ("Gender", user.Gender),
            ("Date of Birth", user.DateOfBirth?.ToString("dd/MM/yyyy")),
            ("Is Alumni", user.IsAlumni?.ToString()),
            ("Student ID", user.StudentId),
            ("Campus", campus != null ? $"{campus.CampusName} ({campus.Address})" : "-"),
            ("Created At", user.CreatedAt?.ToString("dd/MM/yyyy HH:mm:ss"))
        };

        var row = 2;
        foreach (var (field, value) in data)
        {
            worksheet.Cell(row, 1).Value = field;
            worksheet.Cell(row, 2).Value = value ?? "-";
            row++;
        }

        // Format bảng
        worksheet.Range($"A1:B{row - 1}").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        worksheet.Range($"A1:B{row - 1}").Style.Border.InsideBorder = XLBorderStyleValues.Dotted;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"User_{user.Username}_Profile.xlsx"
        );
    }


    [HttpGet]
    public async Task<IActionResult> EditAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "UserManagement";
            var response = await _apiResponse.GetTAsync<EditUserDTO>($"api/User/profile/{id}");

            if (response.IsSuccess && response.Result != null)
            {
                // Lấy thông tin campus nếu cần
                if (response.Result.CampusId.HasValue)
                {
                    var campus =
                        await _apiResponse.GetTAsync<CampusDTO>($"api/Campus/{response.Result.CampusId.Value}");
                    response.Result.CampusName = campus.Result?.CampusName ?? "N/A";
                }

                return View(response.Result);
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "User not found.";
            return RedirectToAction("IndexAdmin", "User");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while loading edit form for user ID: {UserId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("IndexAdmin", "User");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAdmin(EditUserDTO model)
    {
        try
        {
            ViewBag.ActivePage = "UserManagement";
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the information entered.";
                return View(model);
            }

            if (model.UserId <= 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid User ID.";
                return View(model);
            }

            var response = await _apiResponse.PutTAsync<object, object>(
                $"api/User/delete_status?userId={model.UserId}&isDeleted={model.IsDeleted?.ToString().ToLower() ?? "false"}",
                null
            );

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully updated user status for ID: {UserId}", model.UserId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "User status has been updated successfully!";
                TempData["RedirectUrl"] = Url.Action("IndexAdmin", "User");
                return View(response.Result ?? model);
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update user status.";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating user status for ID: {UserId}", model.UserId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> EditUser()
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
                return RedirectToAction("Login", "Auth");

            var responseUser = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{userId}");
            var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");

            if (responseUser.IsSuccess && responseUser.Result != null && responseCampus.IsSuccess &&
                responseCampus.Result != null)
            {
                var editUserViewModel = new EditUserViewModel
                {
                    User = responseUser.Result,
                    Campus = responseCampus.Result
                };

                return View(editUserViewModel);
            }

            return RedirectToAction("NotFound", "Error");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while loading edit profile for user ID: {UserId}", GetUserId());
            return RedirectToAction("NotFound", "Error");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(EditUserViewModel model)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            _logger.LogInformation("Attempting to update user profile for ID: {UserId}", userId);

            if (model.User == null)
            {
                _logger.LogWarning("Model state is invalid or User is null for user ID: {UserId}", userId);

                try
                {
                    var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                    if (responseCampus.IsSuccess && responseCampus.Result != null)
                    {
                        model.Campus = responseCampus.Result;
                        _logger.LogInformation("Reloaded campus data successfully for user ID: {UserId}", userId);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to reload campus data for user ID: {UserId}. Message: {Message}",
                            userId, responseCampus?.Message);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reloading campus data for user ID: {UserId}", userId);
                }

                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please check the information entered.";
                return View(model);
            }

            // Validate required fields
            if (string.IsNullOrWhiteSpace(model.User.FullName))
            {
                _logger.LogWarning("Full name is missing for user ID: {UserId}", userId);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Full name is required.";
                try
                {
                    var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                    if (responseCampus.IsSuccess && responseCampus.Result != null)
                        model.Campus = responseCampus.Result;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reloading campus data after validation failure for user ID: {UserId}",
                        userId);
                }

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.User.Email))
            {
                _logger.LogWarning("Email is missing for user ID: {UserId}", userId);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Email is required.";

                try
                {
                    var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                    if (responseCampus.IsSuccess && responseCampus.Result != null)
                        model.Campus = responseCampus.Result;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reloading campus data after validation failure for user ID: {UserId}",
                        userId);
                }

                return View(model);
            }

            model.User.UserId = userId;

            _logger.LogInformation("Calling API to update user profile for ID: {UserId}", userId);
            var response = await _apiResponse.PutTAsync<UserDTO, UserDTO>("api/user", model.User);

            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully updated user profile for ID: {UserId}", userId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Profile updated successfully!";
                return RedirectToAction("EditUser");
            }

            _logger.LogWarning("Failed to update user profile for ID: {UserId}. API Response: {Message}",
                userId, response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update profile.";

            // Reload campus data on error
            try
            {
                var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
                if (responseCampus.IsSuccess && responseCampus.Result != null)
                {
                    model.Campus = responseCampus.Result;
                    _logger.LogInformation("Reloaded campus data after API failure for user ID: {UserId}", userId);
                }
                else
                {
                    _logger.LogWarning(
                        "Failed to reload campus data after API failure for user ID: {UserId}. Message: {Message}",
                        userId, responseCampus?.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reloading campus data after API failure for user ID: {UserId}", userId);
            }

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating user profile for ID: {UserId}", GetUserId());
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("EditUser");
        }
    }

    // Cập nhật method Profile trong UserController
    [HttpGet]
    public async Task<IActionResult> Profile(int? id)
    {
        var currentUserId = GetUserId();
        var userId = id.HasValue && id != currentUserId ? id.Value : currentUserId;

        try
        {
            // Lấy profile
            var profileResponse = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{userId}");
            if (!profileResponse.IsSuccess || profileResponse.Result == null)
            {
                _logger.LogWarning("Failed to fetch user profile for ID: {UserId}", userId);
                return RedirectToAction("NotFound", "Error");
            }
            
            if(profileResponse.Result.IsDeleted == true)
            {
                _logger.LogWarning("User profile for ID: {UserId} is deleted", userId);
                return RedirectToAction("NotFound", "Error");
            }

            profileResponse.Result.isUser = userId == currentUserId;

            // Gán thông tin user hiện tại
            ViewBag.CurrentUserFullName = CurrentUser.FullName;
            ViewBag.CurrentUserProfilePicture = CurrentUser.ProfilePicture;

            // Lấy dữ liệu bổ sung song song
            var postsTask =
                await _apiResponse.GetTAsync<List<PostViewModel>>($"api/Post/user/{userId}?page=1&limit=20");
            var campusTask = await _apiResponse.GetTAsync<List<CampusDTO>>("api/Campus");
            var friendsTask = await _apiResponse.GetTAsync<List<FriendDTO>>($"api/Friend/Getlistfriends/{userId}");


            var posts = postsTask.IsSuccess && postsTask.Result != null
                ? ProcessPosts(postsTask.Result, userId)
                : new List<PostViewModel>();

            var campus = campusTask.IsSuccess && campusTask.Result != null
                ? campusTask.Result
                : new List<CampusDTO>();

            var myFriend = friendsTask.IsSuccess && friendsTask.Result != null
                ? friendsTask.Result
                : new List<FriendDTO>();

            // Build ViewModel
            var vm = new UserProfileViewModel
            {
                User = profileResponse.Result,
                MyFriend = myFriend,
                Posts = posts,
                CurrentUserId = currentUserId,
                Campus = campus
            };

            return View(vm);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching profile for ID: {UserId}", userId);
            return RedirectToAction("Authorize", "Error");
        }
    }

    private List<PostViewModel> ProcessPosts(List<PostViewModel> posts, int userId)
    {
        foreach (var post in posts)
        {
            if (post.ImageUrls != null && !post.ImageUrls.Any() && string.IsNullOrEmpty(post.MediaUrl))
                post.ImageUrls = null;

            if (post.SharedPostId.HasValue && post.OriginalPost == null)
                _logger.LogWarning("Post {PostId} has SharedPostId={SharedPostId} but OriginalPost is null",
                    post.PostId, post.SharedPostId);

            if (post.OriginalPost != null &&
                post.OriginalPost.ImageUrls != null &&
                !post.OriginalPost.ImageUrls.Any() &&
                string.IsNullOrEmpty(post.OriginalPost.MediaUrl))
                post.OriginalPost.ImageUrls = null;
        }

        posts = posts.OrderByDescending(p => p.CreatedAt).ToList();
        _logger.LogInformation($"Loaded {posts.Count} posts for user {userId} with access control applied");

        return posts;
    }


    public async Task<IActionResult> IndexAdmin(
        string? keyword = null,
        bool? isDeleted = null,
        string? gender = null,
        DateOnly? dob = null,
        long? campus = null,
        int page = 1,
        int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "UserManagement";
            var userId = GetUserId();
            if (userId == 0)
                return RedirectToAction("Login", "Auth");

            // ✅ Nếu không có bất kỳ filter nào, mặc định là chỉ lấy user chưa bị xóa mềm
            var hasFilter =
                !string.IsNullOrEmpty(keyword) ||
                isDeleted.HasValue ||
                !string.IsNullOrEmpty(gender) ||
                dob.HasValue ||
                campus.HasValue; // ✅ kiểm tra campus đúng kiểu long?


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

            if (campus.HasValue)
                queryParams.Add($"campus={campus}");

            var queryString = string.Join("&", queryParams);

            // Call API
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>(
                $"api/User/pagination?{queryString}");

            var campusResponse = await _apiResponse.GetTAsync<List<CampusDTO>>("api/Campus");

            if (responseUser == null || !responseUser.IsSuccess || responseUser.Result == null)
            {
                _logger.LogError("Failed to fetch users: {Message}", responseUser?.Message ?? "Unknown error");
                return View(new UserViewIndexDTO { UserId = userId });
            }

            var campuses = campusResponse.Result.ToList();

            return View(new UserViewIndexDTO
            {
                UserId = userId,
                ListUsers = responseUser.Result,
                Pagination = responseUser.Pagination,

                // Preserve filter state
                Keyword = keyword,
                IsDeleted = isDeleted,
                Gender = gender,
                DateOfBirth = dob,
                Campus = campus,
                ListCampuses = campuses
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching users");
            return View(new UserViewIndexDTO());
        }
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "UserManagement";
            var response = await _apiResponse.PutAsync<object>($"api/User/delete_status?userId={id}&isDeleted=true");

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted user with ID: {UserId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "User has been deleted successfully!";

                var previousUrl = Request.Headers["Referer"].ToString();

                if (!string.IsNullOrEmpty(previousUrl))
                    try
                    {
                        if (Uri.TryCreate(previousUrl, UriKind.Absolute, out var uri))
                        {
                            var relativePath = uri.PathAndQuery;
                            if (Url.IsLocalUrl(relativePath))
                                return Redirect(relativePath);
                        }

                        if (Url.IsLocalUrl(previousUrl))
                            return Redirect(previousUrl);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing previous URL: {PreviousUrl}", previousUrl);
                    }

                return RedirectToAction("IndexAdmin");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to delete user.";
            return RedirectToAction("DetailAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting user with ID: {UserId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("DetailAdmin", new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
                return RedirectToAction("Login", "Auth");

            // Input validation
            if (string.IsNullOrWhiteSpace(oldPassword))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Current password is required.";
                return RedirectToAction("EditUser");
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "New password is required.";
                return RedirectToAction("EditUser");
            }

            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Confirm password is required.";
                return RedirectToAction("EditUser");
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "New password and confirm password do not match.";
                return RedirectToAction("EditUser");
            }

            if (oldPassword == newPassword)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "New password must be different from current password.";
                return RedirectToAction("EditUser");
            }

            // Get current user to verify old password
            var response = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{userId}");

            if (!response.IsSuccess || response.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Unable to verify current password.";
                return RedirectToAction("EditUser");
            }

            // Update password
            var responseUpdate = await _apiResponse.PutTAsync<string, string>("api/auth/change_password", newPassword);

            if (responseUpdate.IsSuccess)
            {
                _logger.LogInformation("Successfully changed password for user ID: {UserId}", userId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Password has been changed successfully!";
                return RedirectToAction("EditUser");
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = responseUpdate.Message ?? "Failed to change password.";
            return RedirectToAction("EditUser");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while changing password for user ID: {UserId}", GetUserId());
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while changing password.";
            return RedirectToAction("EditUser");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAvatar(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please select a valid image file.";
            return RedirectToAction("EditUser");
        }

        var userId = GetUserId();
        if (userId == 0)
            return RedirectToAction("Login", "Auth");

        try
        {
            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(userId.ToString()), "userId");

            var fileContent = new StreamContent(file.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            formData.Add(fileContent, "File", file.FileName);

            // Sửa từ POST thành PUT và đúng endpoint
            var response = await _apiResponse.PutMultipartAsync<ResponseDTO<object>>("api/User/profile_img", formData);

            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully uploaded avatar for user ID: {UserId}", userId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Avatar has been uploaded successfully!";
            }
            else
            {
                _logger.LogError("Failed to upload avatar for user ID: {UserId}. Error: {ErrorMessage}", userId,
                    response.Message);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response.Message ?? "Failed to upload avatar.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while uploading avatar for user ID: {UserId}", userId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while uploading avatar.";
        }

        return RedirectToAction("EditUser");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadCover(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please select a valid image file.";
            return RedirectToAction("EditUser");
        }

        var userId = GetUserId();
        if (userId == 0)
            return RedirectToAction("Login", "Auth");

        try
        {
            using var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(userId.ToString()), "userId");

            var fileContent = new StreamContent(file.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            formData.Add(fileContent, "File", file.FileName);

            var response = await _apiResponse.PutMultipartAsync<ResponseDTO<object>>("api/User/cover_img", formData);

            if (response.IsSuccess && response.Result != null)
            {
                _logger.LogInformation("Successfully uploaded cover image for user ID: {UserId}", userId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Cover image has been uploaded successfully!";
            }
            else
            {
                _logger.LogError("Failed to upload cover image for user ID: {UserId}. Error: {ErrorMessage}", userId,
                    response.Message);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response.Message ?? "Failed to upload cover image.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while uploading cover image for user ID: {UserId}", userId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred while uploading cover image.";
        }

        return RedirectToAction("EditUser");
    }


    private bool IsPasswordStrong(string password)
    {
        return password.Length >= 8 &&
               password.Any(char.IsUpper) &&
               password.Any(char.IsLower) &&
               password.Any(char.IsDigit);
    }

    public async Task<IActionResult> SearchUsers(
        string? keyword = null,
        string? gender = null,
        bool? isDeleted = false,
        DateOnly? dob = null)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is null. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            var queryParams = new List<string>();

            // ✅ Add null check before encoding
            if (!string.IsNullOrWhiteSpace(keyword))
                queryParams.Add($"keyword={Uri.EscapeDataString(keyword!)}");

            if (!string.IsNullOrWhiteSpace(gender))
                queryParams.Add($"gender={Uri.EscapeDataString(gender!)}");

            if (isDeleted.HasValue)
                queryParams.Add($"isDeleted={isDeleted.Value.ToString().ToLower()}");

            if (dob.HasValue)
                queryParams.Add($"dob={dob.Value:yyyy-MM-dd}");

            var query = string.Join("&", queryParams);
            var apiUrl = $"api/user/search?{query}";

            var response = await _apiResponse.GetTAsync<List<UserDTO>>(apiUrl);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogWarning("No users found or API returned error.");
                return View("IndexAdmin", new UserViewIndexDTO
                {
                    UserId = userId,
                    ListUsers = new List<UserDTO>(),
                    Pagination = null
                });
            }

            return View("IndexAdmin", new UserViewIndexDTO
            {
                UserId = userId,
                ListUsers = response.Result,
                Pagination = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when searching users.");

            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            return View("IndexAdmin", new UserViewIndexDTO
            {
                UserId = userId,
                ListUsers = new List<UserDTO>(),
                Pagination = null
            });
        }
    }
}