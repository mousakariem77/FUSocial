using System.Net.Http.Headers;
using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class GroupController : BaseController
{
    private readonly ApiService _apiService;

    public GroupController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<BaseController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _apiService = apiService;
    }

    protected UserViewModel CurrentUser => GetCurrentUserFromToken();

    public async Task<IActionResult> IndexUser()
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var currentUser = CurrentUser;
            ViewBag.CurrentUserFullName = CurrentUser.FullName;
            ViewBag.CurrentUserProfilePicture = CurrentUser.ProfilePicture;

            var responseGroup = await _apiResponse.GetTAsync<List<GroupDTO>>("api/group");
            var responseGroupMember = await _apiResponse.GetTAsync<List<GroupMemberDTO>>("api/groupmember");

            if (responseGroup == null || !responseGroup.IsSuccess || responseGroup.Result == null)
                return View(new GroupViewIndexDTO
                {
                    UserId = userId,
                    CurrentUser = currentUser
                });

            if (responseGroupMember == null || !responseGroupMember.IsSuccess || responseGroupMember.Result == null)
                return View(new GroupViewIndexDTO
                {
                    UserId = userId,
                    CurrentUser = currentUser
                });

            var userPendingGroups = new HashSet<long>();
            try
            {
                var allGroups = responseGroup.Result;
                foreach (var group in allGroups)
                    try
                    {
                        var responsePendingCheck =
                            await _apiResponse.GetTAsync<List<GroupMemberDTO>>(
                                $"api/GroupMember/pending/{group.GroupId}");
                        if (responsePendingCheck?.IsSuccess == true && responsePendingCheck.Result != null)
                        {
                            var userPendingRequest =
                                responsePendingCheck.Result.FirstOrDefault(r => r.UserId == userId);
                            if (userPendingRequest != null) userPendingGroups.Add(group.GroupId);
                        }
                    }
                    catch
                    {
                        // Ignore individual group check failures
                    }
            }
            catch
            {
                // Ignore pending requests fetch failures
            }

            // ✅ NEW: Handle URL-based notifications (from redirects)
            var urlParams = Request.Query;
            if (urlParams.ContainsKey("success"))
            {
                ViewBag.ShowNotification = "true";
                ViewBag.NotificationType = "success";
                ViewBag.NotificationMessage = urlParams["success"].ToString();
            }
            else if (urlParams.ContainsKey("error"))
            {
                ViewBag.ShowNotification = "true";
                ViewBag.NotificationType = "error";
                ViewBag.NotificationMessage = urlParams["error"].ToString();
            }
            else if (urlParams.ContainsKey("info"))
            {
                ViewBag.ShowNotification = "true";
                ViewBag.NotificationType = "info";
                ViewBag.NotificationMessage = urlParams["info"].ToString();
            }

            // Legacy TempData support (still keep for backward compatibility)
            ViewBag.SuccessMessage = TempData["Success"];
            ViewBag.ErrorMessage = TempData["Error"];
            ViewBag.InfoMessage = TempData["Info"];

            return View(new GroupViewIndexDTO
            {
                UserId = userId,
                CurrentUser = currentUser,
                ListGroups = responseGroup.Result,
                ListGroupMembers = responseGroupMember.Result,
                UserPendingGroups = userPendingGroups
            });
        }
        catch
        {
            return View(new GroupViewIndexDTO
            {
                UserId = 0,
                CurrentUser = new UserViewModel()
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> EditAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "GroupManagement";
            var currentUser = GetCurrentUserFromToken();

            // Fetch group details
            var responseGroup = await _apiResponse.GetTAsync<GroupDTO>($"api/group/{id}");
            if (responseGroup == null || !responseGroup.IsSuccess || responseGroup.Result == null)
                return RedirectToAction("NotFound", "Error");

            var group = responseGroup.Result;

            // Fetch APPROVED members with user information
            var responseApprovedMembers =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/approved/{id}");
            if (responseApprovedMembers == null || !responseApprovedMembers.IsSuccess ||
                responseApprovedMembers.Result == null)
                return RedirectToAction("NotFound", "Error");

            var approvedMembers = responseApprovedMembers.Result;

            // Check if current user is an approved member
            var userMembership = approvedMembers.FirstOrDefault(m => m.UserId == group.CreatedBy);
            var isMember = userMembership != null;
            var isAdmin = userMembership?.Role?.ToLower() == "admin";

            var hasPendingRequest = false;
            if (!isMember && !isAdmin)
                try
                {
                    var responsePendingCheck =
                        await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/pending/{id}");
                    if (responsePendingCheck.IsSuccess && responsePendingCheck.Result != null)
                        hasPendingRequest = responsePendingCheck.Result.Any(r => r.UserId == group.CreatedBy);
                }
                catch
                {
                    // Ignore pending check errors
                }

            // Check privacy and membership permissions
            var canViewContent = true;
            var canCreatePost = false;
            var needsToJoin = false;

            var privacyLevel = group.PrivacyLevel?.ToLower();

            if (privacyLevel == "private" || privacyLevel == "secret")
            {
                canViewContent = isMember;
                canCreatePost = isMember;
                needsToJoin = !isMember && !hasPendingRequest;
            }
            else
            {
                canViewContent = true;
                canCreatePost = isMember;
                needsToJoin = !isMember && !hasPendingRequest;
            }

            var posts = new List<PostViewModel>();

            // Only load posts if user can view content
            if (canViewContent)
                try
                {
                    var postsResponse =
                        await _apiResponse.GetTAsync<List<PostViewModel>>($"api/Post/group/{id}?page=1&limit=20");
                    if (postsResponse.IsSuccess && postsResponse.Result != null)
                    {
                        posts = postsResponse.Result;

                        // Process posts
                        foreach (var post in posts)
                        {
                            if (post.ImageUrls != null && !post.ImageUrls.Any() && string.IsNullOrEmpty(post.MediaUrl))
                                post.ImageUrls = null;

                            if (post.OriginalPost != null &&
                                post.OriginalPost.ImageUrls != null &&
                                !post.OriginalPost.ImageUrls.Any() &&
                                string.IsNullOrEmpty(post.OriginalPost.MediaUrl))
                                post.OriginalPost.ImageUrls = null;
                        }

                        posts = posts.OrderByDescending(p => p.CreatedAt).ToList();
                    }
                }
                catch
                {
                    // Ignore post loading errors
                }

            var groupViewDetailDTO = new GroupViewDetailDTO
            {
                Group = group,
                Members = approvedMembers,
                CurrentUser = currentUser,
                UserId = (int)group.CreatedBy,
                Posts = posts,
                IsMember = isMember,
                IsAdmin = isAdmin,
                CanViewContent = canViewContent,
                CanCreatePost = canCreatePost,
                NeedsToJoin = needsToJoin,
                HasPendingRequest = hasPendingRequest
            };

            return View(groupViewDetailDTO);
        }
        catch
        {
            return RedirectToAction("Error", "Error");
        }
    }

    [HttpPost]
    public async Task<IActionResult> EditAdmin(GroupViewDetailDTO groupDto)
    {
        await SetViewBagData(groupDto.Group.CreatedBy);

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please check the information entered.";
            return View(groupDto);
        }

        if (groupDto.Group.GroupId <= 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Invalid group ID.";
            return View(groupDto);
        }

        try
        {
            var response = await _apiResponse.PutTAsync<GroupDTO, GroupDTO>("api/group", groupDto.Group);

            if (response?.IsSuccess == true)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = $"Group '{groupDto.Group.Name}' has been updated successfully!";
                groupDto.Group = response.Result;
                return View(groupDto);
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to update group. Please try again.";
            return View(groupDto);
        }
        catch
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred. Please try again later.";
            return View(groupDto);
        }
    }

    private async Task SetViewBagData(long? createdBy)
    {
        try
        {
            if (createdBy.HasValue)
            {
                var responseUser = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{createdBy.Value}");

                if (responseUser.IsSuccess && responseUser.Result != null)
                {
                    ViewBag.imgUrl = responseUser.Result.ProfilePicture ?? "/img/avatar.jpg";
                    ViewBag.Fullname = responseUser.Result.FullName ?? "User";
                    return;
                }
            }

            ViewBag.imgUrl = "/img/avatar.jpg";
            ViewBag.Fullname = "User";
        }
        catch
        {
            ViewBag.imgUrl = "/img/avatar.jpg";
            ViewBag.Fullname = "User";
        }
    }

    public async Task<IActionResult> IndexAdmin(int page = 1, int limit = 5)
    {
        try
        {
            ViewBag.ActivePage = "GroupManagement";
            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var responseGroup = await _apiResponse.GetTAsync<List<GroupDTO>>(
                $"api/Group/pagination?page={page}&limit={limit}");

            if (responseGroup == null || !responseGroup.IsSuccess || responseGroup.Result == null)
                return View(new GroupViewIndexDTO { UserId = userId });

            var pagination = responseGroup.Pagination;

            return View(new GroupViewIndexDTO
            {
                UserId = userId,
                ListGroups = responseGroup.Result,
                Pagination = pagination
            });
        }
        catch
        {
            return View(new GroupViewIndexDTO());
        }
    }

    public IActionResult CreateUser()
    {
        ViewBag.CurrentUserName = _tokenHelper.getNameNoToken();
        return View();
    }

    private string GetReturnUrl()
    {
        // Check if there's a return URL in the request
        var returnUrl = Request.Query["returnUrl"].FirstOrDefault();
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return returnUrl;

        // Check the referer
        var referer = Request.Headers["Referer"].ToString();
        if (!string.IsNullOrEmpty(referer) && referer.Contains(Request.Host.Value))
            try
            {
                var uri = new Uri(referer);
                var relativePath = uri.PathAndQuery;
                if (Url.IsLocalUrl(relativePath)) return relativePath;
            }
            catch
            {
                // Ignore URL parsing errors
            }

        // Default fallback
        return "/Group/IndexUser";
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser(GroupDTO groupDto)
    {
        try
        {
            var currentUserId = GetUserId();

            if (!ModelState.IsValid)
            {
                // Use JavaScript to show modal notification
                TempData["ShowNotification"] = "true";
                TempData["NotificationType"] = "error";
                TempData["NotificationMessage"] = "Please check the information entered.";
                return View(groupDto);
            }

            if (string.IsNullOrWhiteSpace(groupDto.Name))
            {
                TempData["ShowNotification"] = "true";
                TempData["NotificationType"] = "error";
                TempData["NotificationMessage"] = "Group name is required.";
                return View(groupDto);
            }

            if (currentUserId == 0 || currentUserId == null)
            {
                TempData["ShowNotification"] = "true";
                TempData["NotificationType"] = "error";
                TempData["NotificationMessage"] = "Unable to identify current user.";
                return View(groupDto);
            }

            // Handle default image if no file uploaded
            if (groupDto.File == null || groupDto.File.Length == 0)
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "avatar.jpg");

                if (System.IO.File.Exists(filePath))
                {
                    var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                    groupDto.File = new FormFile(fileStream, 0, fileStream.Length, "file", "group.jpg")
                    {
                        Headers = new HeaderDictionary(),
                        ContentType = "image/jpg"
                    };
                }
                else
                {
                    TempData["ShowNotification"] = "true";
                    TempData["NotificationType"] = "error";
                    TempData["NotificationMessage"] = "Default group image not found.";
                    return View(groupDto);
                }
            }

            // Build form data
            using var formData = new MultipartFormDataContent();

            // Add form fields
            formData.Add(new StringContent(currentUserId.ToString()), "CreatedBy");
            formData.Add(new StringContent(groupDto.Name ?? string.Empty), "Name");
            formData.Add(new StringContent(groupDto.Description ?? string.Empty), "Description");
            formData.Add(new StringContent(groupDto.PrivacyLevel ?? "public"), "PrivacyLevel");
            formData.Add(new StringContent(groupDto.MediaUrl ?? string.Empty), "MediaUrl");

            var createAtStr = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            formData.Add(new StringContent(createAtStr), "CreatedAt");
            formData.Add(new StringContent(currentUserId.ToString()), "CreatedBy");
            formData.Add(new StringContent(currentUserId.ToString()), "UpdatedBy");

            // Set default values
            formData.Add(new StringContent("false"), "IsDeleted");
            formData.Add(new StringContent(groupDto.IsActive.ToString().ToLower()), "IsActive");

            // Add file
            var fileContent = new StreamContent(groupDto.File.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(groupDto.File.ContentType);
            formData.Add(fileContent, "File", groupDto.File.FileName);

            var response = await _apiResponse.PostMultipartAsync<object>("api/Group", formData);

            if (response.IsSuccess)
            {
                // Success - redirect with success notification
                var returnUrl = GetReturnUrl();
                return RedirectToAction("IndexUser", new
                {
                    success = Uri.EscapeDataString($"Group '{groupDto.Name}' has been created successfully! 🎉")
                });
            }

            // Failure - show error on current page
            TempData["ShowNotification"] = "true";
            TempData["NotificationType"] = "error";
            TempData["NotificationMessage"] = response.Message ?? "Unable to create group.";
            return View(groupDto);
        }
        catch
        {
            TempData["ShowNotification"] = "true";
            TempData["NotificationType"] = "error";
            TempData["NotificationMessage"] = "An error occurred while creating the group. Please try again.";
            return View(groupDto);
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteUser(int groupId)
    {
        try
        {
            Console.WriteLine("Deleting group with ID: " + groupId);
            var response = await _apiResponse.DeleteTAsync<string>($"api/group/{groupId}");

            if (response == null || !response.IsSuccess) return RedirectToAction("NotFound", "Error");

            return RedirectToAction("IndexUser");
        }
        catch
        {
            return RedirectToAction("Error", "Error");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "GroupManagement";
            var response = await _apiResponse.PutAsync<object>($"api/Group/delete_status?groupId={id}&isDeleted=true");

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted group with ID: {GroupId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Group has been deleted successfully!";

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
            TempData["ErrorMessage"] = response?.Message ?? "Failed to delete group.";
            return RedirectToAction("DetailAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting group with ID: {GroupId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("DetailAdmin", new { id });
        }
    }

    public async Task<IActionResult> DetailAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "GroupManagement";
            var currentUser = GetCurrentUserFromToken();

            // Fetch group details
            var responseGroup = await _apiResponse.GetTAsync<GroupDTO>($"api/group/{id}");
            if (responseGroup == null || !responseGroup.IsSuccess || responseGroup.Result == null)
                return RedirectToAction("NotFound", "Error");

            var group = responseGroup.Result;

            // Fetch APPROVED members with user information
            var responseApprovedMembers =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/approved/{id}");
            if (responseApprovedMembers == null || !responseApprovedMembers.IsSuccess ||
                responseApprovedMembers.Result == null)
                return RedirectToAction("NotFound", "Error");

            var approvedMembers = responseApprovedMembers.Result;

            // Check if current user is an approved member
            var userMembership = approvedMembers.FirstOrDefault(m => m.UserId == group.CreatedBy);
            var isMember = userMembership != null;
            var isAdmin = userMembership?.Role?.ToLower() == "admin";

            var hasPendingRequest = false;
            if (!isMember && !isAdmin)
                try
                {
                    var responsePendingCheck =
                        await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/pending/{id}");
                    if (responsePendingCheck.IsSuccess && responsePendingCheck.Result != null)
                        hasPendingRequest = responsePendingCheck.Result.Any(r => r.UserId == group.CreatedBy);
                }
                catch
                {
                    // Ignore pending check errors
                }

            // Check privacy and membership permissions
            var canViewContent = true;
            var canCreatePost = false;
            var needsToJoin = false;

            var privacyLevel = group.PrivacyLevel?.ToLower();

            if (privacyLevel == "private" || privacyLevel == "secret")
            {
                canViewContent = isMember;
                canCreatePost = isMember;
                needsToJoin = !isMember && !hasPendingRequest;
            }
            else
            {
                canViewContent = true;
                canCreatePost = isMember;
                needsToJoin = !isMember && !hasPendingRequest;
            }

            var posts = new List<PostViewModel>();

            // Only load posts if user can view content
            if (canViewContent)
                try
                {
                    var postsResponse =
                        await _apiResponse.GetTAsync<List<PostViewModel>>($"api/Post/group/{id}?page=1&limit=20");
                    if (postsResponse.IsSuccess && postsResponse.Result != null)
                    {
                        posts = postsResponse.Result;

                        // Process posts
                        foreach (var post in posts)
                        {
                            if (post.ImageUrls != null && !post.ImageUrls.Any() && string.IsNullOrEmpty(post.MediaUrl))
                                post.ImageUrls = null;

                            if (post.OriginalPost != null &&
                                post.OriginalPost.ImageUrls != null &&
                                !post.OriginalPost.ImageUrls.Any() &&
                                string.IsNullOrEmpty(post.OriginalPost.MediaUrl))
                                post.OriginalPost.ImageUrls = null;
                        }

                        posts = posts.OrderByDescending(p => p.CreatedAt).ToList();
                    }
                }
                catch
                {
                    // Ignore post loading errors
                }

            var groupViewDetailDTO = new GroupViewDetailDTO
            {
                Group = group,
                Members = approvedMembers,
                CurrentUser = currentUser,
                UserId = (int)group.CreatedBy,
                Posts = posts,
                IsMember = isMember,
                IsAdmin = isAdmin,
                CanViewContent = canViewContent,
                CanCreatePost = canCreatePost,
                NeedsToJoin = needsToJoin,
                HasPendingRequest = hasPendingRequest
            };

            return View(groupViewDetailDTO);
        }
        catch
        {
            return RedirectToAction("Error", "Error");
        }
    }

    public async Task<IActionResult> DetailUser(int id)
    {
        try
        {
            var currentUser = GetCurrentUserFromToken();
            var userId = GetUserId();

            if (userId == 0) return RedirectToAction("Login", "Auth");

            // Fetch group details
            var responseGroup = await _apiResponse.GetTAsync<GroupDTO>($"api/group/{id}");
            if (responseGroup == null || !responseGroup.IsSuccess || responseGroup.Result == null)
                return RedirectToAction("NotFound", "Error");

            var group = responseGroup.Result;

            // Fetch APPROVED members with user information
            var responseApprovedMembers =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/approved/{id}");
            if (responseApprovedMembers == null || !responseApprovedMembers.IsSuccess ||
                responseApprovedMembers.Result == null)
                return RedirectToAction("NotFound", "Error");

            var approvedMembers = responseApprovedMembers.Result;

            // Check if current user is an approved member
            var userMembership = approvedMembers.FirstOrDefault(m => m.UserId == userId);
            var isMember = userMembership != null;
            var isAdmin = userMembership?.Role?.ToLower() == "admin";

            var hasPendingRequest = false;
            if (!isMember && !isAdmin)
                try
                {
                    var responsePendingCheck =
                        await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/pending/{id}");
                    if (responsePendingCheck.IsSuccess && responsePendingCheck.Result != null)
                        hasPendingRequest = responsePendingCheck.Result.Any(r => r.UserId == userId);
                }
                catch
                {
                    // Ignore pending check errors
                }

            // Check privacy and membership permissions
            var canViewContent = true;
            var canCreatePost = false;
            var needsToJoin = false;

            var privacyLevel = group.PrivacyLevel?.ToLower();

            if (privacyLevel == "private" || privacyLevel == "secret")
            {
                canViewContent = isMember;
                canCreatePost = isMember;
                needsToJoin = !isMember && !hasPendingRequest;
            }
            else
            {
                canViewContent = true;
                canCreatePost = isMember;
                needsToJoin = !isMember && !hasPendingRequest;
            }

            var posts = new List<PostViewModel>();

            // Only load posts if user can view content
            if (canViewContent)
                try
                {
                    var postsResponse =
                        await _apiResponse.GetTAsync<List<PostViewModel>>($"api/Post/group/{id}?page=1&limit=20");
                    if (postsResponse.IsSuccess && postsResponse.Result != null)
                    {
                        posts = postsResponse.Result;

                        // Process posts
                        foreach (var post in posts)
                        {
                            if (post.ImageUrls != null && !post.ImageUrls.Any() && string.IsNullOrEmpty(post.MediaUrl))
                                post.ImageUrls = null;

                            if (post.OriginalPost != null &&
                                post.OriginalPost.ImageUrls != null &&
                                !post.OriginalPost.ImageUrls.Any() &&
                                string.IsNullOrEmpty(post.OriginalPost.MediaUrl))
                                post.OriginalPost.ImageUrls = null;
                        }

                        posts = posts.OrderByDescending(p => p.CreatedAt).ToList();
                    }
                }
                catch
                {
                    // Ignore post loading errors
                }

            var responeseSurgetGroup = await _apiResponse.GetTAsync<List<GroupDTO>>("api/Group");

            // ✅ NEW: Handle URL-based notifications (from redirects)
            var urlParams = Request.Query;
            if (urlParams.ContainsKey("success"))
            {
                ViewBag.ShowNotification = "true";
                ViewBag.NotificationType = "success";
                ViewBag.NotificationMessage = urlParams["success"].ToString();
            }
            else if (urlParams.ContainsKey("error"))
            {
                ViewBag.ShowNotification = "true";
                ViewBag.NotificationType = "error";
                ViewBag.NotificationMessage = urlParams["error"].ToString();
            }
            else if (urlParams.ContainsKey("info"))
            {
                ViewBag.ShowNotification = "true";
                ViewBag.NotificationType = "info";
                ViewBag.NotificationMessage = urlParams["info"].ToString();
            }

            var groupViewDetailDTO = new GroupViewDetailDTO
            {
                Group = group,
                surgetGroup = responeseSurgetGroup.Result ?? new List<GroupDTO>(),
                Members = approvedMembers,
                CurrentUser = currentUser,
                UserId = userId,
                Posts = posts,
                IsMember = isMember,
                IsAdmin = isAdmin,
                CanViewContent = canViewContent,
                CanCreatePost = canCreatePost,
                NeedsToJoin = needsToJoin,
                HasPendingRequest = hasPendingRequest
            };

            return View(groupViewDetailDTO);
        }
        catch
        {
            return RedirectToAction("Error", "Error");
        }
    }

    public async Task<IActionResult> EditUser(int id)
    {
        ViewBag.CurrentUserName = _tokenHelper.getNameNoToken();

        try
        {
            var response = await _apiResponse.GetTAsync<GroupDTO>($"api/group/{id}");

            if (response == null || !response.IsSuccess) return RedirectToAction("NotFound", "Error");

            return View(response.Result);
        }
        catch
        {
            return RedirectToAction("Error", "Error");
        }
    }

    [HttpPost]
    public async Task<IActionResult> EditUser(GroupDTO group)
    {
        ViewBag.CurrentUserName = _tokenHelper.getNameNoToken();

        if (!ModelState.IsValid) return View(group);

        try
        {
            var response = await _apiResponse.PutTAsync<GroupDTO, GroupDTO>("api/group", group);

            if (response == null || !response.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "Update failed.");
                return View(group);
            }

            return RedirectToAction("IndexUser");
        }
        catch
        {
            return RedirectToAction("Error", "Error");
        }
    }

    [HttpPost]
    public async Task<IActionResult> ApproveJoinRequest(long groupId, long userId)
    {
        try
        {
            var currentUserId = GetUserId();
            if (currentUserId == 0)
                return Json(new { success = false, message = "Please login to perform this action." });

            // Verify that current user is admin of the group
            var responseApprovedMembers =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/approved/{groupId}");
            if (responseApprovedMembers?.IsSuccess == true && responseApprovedMembers.Result != null)
            {
                var currentUserMembership =
                    responseApprovedMembers.Result.FirstOrDefault(m => m.UserId == currentUserId);
                if (currentUserMembership?.Role?.ToLower() != "admin")
                    return Json(new { success = false, message = "You don't have permission to perform this action." });
            }
            else
            {
                return Json(new { success = false, message = "Unable to verify admin permission." });
            }

            var requestData = new ApproveRequestDTO
            {
                GroupId = groupId,
                UserId = userId
            };

            var response =
                await _apiResponse.PostTAsync<ApproveRequestDTO, string>("api/GroupMember/approve", requestData);

            if (response?.IsSuccess == true)
                return Json(new { success = true, message = "Join request approved successfully." });

            return Json(new { success = false, message = response?.Message ?? "Failed to approve request." });
        }
        catch
        {
            return Json(new { success = false, message = "An error occurred while approving the request." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> RejectJoinRequest(long groupId, long userId)
    {
        try
        {
            var currentUserId = GetUserId();
            if (currentUserId == 0)
                return Json(new { success = false, message = "Please login to perform this action." });

            // Verify that current user is admin of the group
            var responseApprovedMembers =
                await _apiResponse.GetTAsync<List<GroupMemberDTO>>($"api/GroupMember/approved/{groupId}");
            if (responseApprovedMembers?.IsSuccess == true && responseApprovedMembers.Result != null)
            {
                var currentUserMembership =
                    responseApprovedMembers.Result.FirstOrDefault(m => m.UserId == currentUserId);
                if (currentUserMembership?.Role?.ToLower() != "admin")
                    return Json(new { success = false, message = "You don't have permission to perform this action." });
            }
            else
            {
                return Json(new { success = false, message = "Unable to verify admin permission." });
            }

            var requestData = new ApproveRequestDTO
            {
                GroupId = groupId,
                UserId = userId
            };

            var response =
                await _apiResponse.PostTAsync<ApproveRequestDTO, string>("api/GroupMember/reject", requestData);

            if (response?.IsSuccess == true)
                return Json(new { success = true, message = "Join request rejected successfully." });

            return Json(new { success = false, message = response?.Message ?? "Failed to reject request." });
        }
        catch
        {
            return Json(new { success = false, message = "An error occurred while rejecting the request." });
        }
    }

    public async Task<IActionResult> SearchGroups(
        string? keyword,
        bool? isActive = null,
        string? privacyLevel = null,
        bool? isDeleted = false,
        int page = 1,
        int limit = 10)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            // Calculate offset from page and limit
            var offset = (page - 1) * limit;

            // Build URL query string
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword)) queryParams.Add($"keyword={keyword}");
            if (isActive.HasValue) queryParams.Add($"isActive={isActive.Value}");
            if (!string.IsNullOrWhiteSpace(privacyLevel)) queryParams.Add($"privacyLevel={privacyLevel}");
            if (isDeleted.HasValue) queryParams.Add($"isDeleted={isDeleted.Value}");
            queryParams.Add($"page={page}");
            queryParams.Add($"limit={limit}");

            var queryString = string.Join("&", queryParams);
            var url = $"api/Group/search?{queryString}";

            // Call API
            var response = await _apiResponse.GetTAsync<List<GroupDTO>>(url);

            if (response == null || !response.IsSuccess || response.Result == null)
                return View("IndexAdmin", new GroupViewIndexDTO { UserId = userId });

            return View("IndexAdmin", new GroupViewIndexDTO
            {
                UserId = userId,
                ListGroups = response.Result,
                Pagination = response.Pagination
            });
        }
        catch
        {
            return View("IndexAdmin", new GroupViewIndexDTO());
        }
    }

    public async Task<IActionResult> Search(string searchTerm)
    {
        try
        {
            var userId = GetUserId();
            if (userId == 0)
            {
                _logger.LogWarning("User ID is 0. Redirecting to login.");
                return RedirectToAction("Login", "Auth");
            }

            if (string.IsNullOrWhiteSpace(searchTerm)) return RedirectToAction("IndexUser");

            _logger.LogInformation("Searching for groups with term: {SearchTerm}", searchTerm);

            // G?i API t�m ki?m nh�m
            var response =
                await _apiResponse.GetTAsync<List<GroupDTO>>(
                    $"api/group/search?keyword={Uri.EscapeDataString(searchTerm)}");
            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Failed to search groups: {Message}", response?.Message ?? "Unknown error.");
                TempData["ErrorMessage"] = "Failed to search groups: " + (response?.Message ?? "Unknown error");
                return View("IndexUser", new GroupViewIndexDTO { UserId = userId });
            }

            // ? TH�M: L?y danh s�ch group members ?? t�nh s? l??ng th�nh vi�n
            var groupMembersResponse = await _apiResponse.GetTAsync<List<GroupMemberDTO>>("api/groupmember");
            var groupMembers = groupMembersResponse?.Result ?? new List<GroupMemberDTO>();

            // ? TH�M: L?y pending requests c?a user hi?n t?i
            var userPendingGroups = groupMembers
                .Where(m => m.UserId == userId &&
                            (m.Status == "pending" || m.Status == "Pending") &&
                            m.IsActive == true &&
                            !m.IsDeleted.GetValueOrDefault(false))
                .Select(m => m.GroupId)
                .ToHashSet();

            var viewModel = new GroupViewIndexDTO
            {
                UserId = userId,
                ListGroups = response.Result,
                ListGroupMembers = groupMembers, // ? TH�M d�ng n�y
                UserPendingGroups = userPendingGroups, // ? TH�M d�ng n�y  
                SearchKeyword = searchTerm
            };

            return View("IndexUser", viewModel);
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while searching for groups: {Message}", e.Message);
            TempData["ErrorMessage"] = "An error occurred while searching for groups: " + e.Message;
            return RedirectToAction("IndexUser");
        }
    }
}