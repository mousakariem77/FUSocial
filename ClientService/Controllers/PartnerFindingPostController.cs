using ClientService.DTO;
using ClientService.Services;
using ClientService.Services.CacheService;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class PartnerFindingPostController : BaseController
{
    private readonly ApiService _apiService;

    public PartnerFindingPostController(
        ApiService apiService,
        IFriendsCache friendsCache,
        ApiResponse apiResponse,
        TokenHelper tokenHelper,
        ILogger<PartnerFindingPostController> logger)
        : base(friendsCache, apiResponse, tokenHelper, logger)
    {
        _apiService = apiService;
    }

    private async Task<List<UserDTO>> GetAcceptedFriendsAsync(int currentUserId)
    {
        try
        {
            var responseFriend =
                await _apiResponse.GetTAsync<List<FriendDTO>>($"api/Friend/Getlistfriends/{currentUserId}");
            var responseUsers = await _apiResponse.GetTAsync<List<UserDTO>>("api/User");

            var friends = responseFriend.Result ?? new List<FriendDTO>();
            var allUsers = responseUsers.Result ?? new List<UserDTO>();

            var acceptedFriendIds = friends
                .Where(f => f.Status == "Accepted")
                .Select(f => f.UserId1 == currentUserId ? f.UserId2 : f.UserId1)
                .ToList();

            // Filter users who are accepted friends
            return allUsers.Where(u => acceptedFriendIds.Contains(u.UserId)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading accepted friends for user {UserId}", currentUserId);
            return new List<UserDTO>();
        }
    }

    public async Task<IActionResult> EditUser(int id)
    {
        try
        {
            var currentUserId = GetUserId();
            if (currentUserId == 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please login to edit a partner finding post.";
                return RedirectToAction("Login", "Auth");
            }

            // Get the existing partner post
            var partnerPostResponse = await _apiResponse.GetTAsync<PartnerFindingPostDTO>($"api/PartnerFinding/{id}");
            if (partnerPostResponse?.IsSuccess != true || partnerPostResponse.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Partner finding post not found.";
                return RedirectToAction("IndexUser");
            }

            var partnerPost = partnerPostResponse.Result;

            // Check if the current user is the creator or has permission to edit
            if (partnerPost.CreatedBy != currentUserId)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You don't have permission to edit this post.";
                return RedirectToAction("IndexUser");
            }

            // Get accepted friends
            var acceptedFriends = await GetAcceptedFriendsAsync(currentUserId) ?? new List<UserDTO>();

            // Get current user info
            var responseUser = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{currentUserId}");

            var dto = new CreatePartnerViewModels
            {
                PartnerPost = partnerPost,
                Users = acceptedFriends,
                User = responseUser.Result ?? new UserDTO()
            };

            _logger.LogInformation(
                $"Loaded partner post {id} for editing with {acceptedFriends.Count} friends for user {currentUserId}");
            return View(dto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, $"Error occurred while loading edit partner finding post page for ID: {id}");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load the page. Please try again.";
            return RedirectToAction("IndexUser");
        }
    }

    [HttpPost]
    public async Task<IActionResult> RequestToJoinUser(PartnerFindingViewDetailModel data)
    {
        var response =
            await _apiResponse.PostTAsync<RequestJoinPartnerDTO, string>("api/PartnerFinding/request-join",
                data.RequestJoinPartner);
        if (response?.IsSuccess == true)
        {
            TempData["Success"] = "true";
            TempData["SuccessMessage"] = "Request to join partner finding post sent successfully!";
            _logger.LogInformation(
                $"Request to join partner finding post {data.RequestJoinPartner.PartnerFindingPostId} sent successfully.");
        }
        else
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to send request to join partner finding post.";
            _logger.LogWarning(
                $"Failed to send request to join partner finding post {data.RequestJoinPartner.PartnerFindingPostId}: {response?.Message}");
        }

        return RedirectToAction("DetailUser", new { id = data.RequestJoinPartner.PartnerFindingPostId });
    }

    [HttpPost]
    public async Task<IActionResult> EditUser(CreatePartnerViewModels dto)
    {
        var currentUserId = GetUserId();
        if (currentUserId == 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please login to edit a partner finding post.";
            return RedirectToAction("Login", "Auth");
        }

        // Remove User validation keys since they're not part of the form submission
        var userValidationKeys = ModelState.Keys.Where(k => k.StartsWith("User.")).ToList();
        foreach (var key in userValidationKeys)
            ModelState.Remove(key);

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Model validation failed for edit");
            await ReloadEditViewModelDataAsync(dto, currentUserId);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please check the information entered.";
            return View(dto);
        }

        try
        {
            // Verify the post exists and user has permission
            var existingPostResponse =
                await _apiResponse.GetTAsync<PartnerFindingPostDTO>(
                    $"api/PartnerFinding/{dto.PartnerPost.PartnerFindingPostId}");
            if (existingPostResponse?.IsSuccess != true || existingPostResponse.Result == null)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Partner finding post not found.";
                return RedirectToAction("IndexUser");
            }

            var existingPost = existingPostResponse.Result;
            if (existingPost.CreatedBy != currentUserId)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You don't have permission to edit this post.";
                return RedirectToAction("IndexUser");
            }

            // Preserve original creation info and update modification info
            dto.PartnerPost.CreatedBy = existingPost.CreatedBy;
            dto.PartnerPost.CreatedAt = existingPost.CreatedAt;
            dto.PartnerPost.UpdatedAt = DateTime.Now;
            dto.PartnerPost.IsDeleted = false;

            // Set team member properties if any
            if (dto.PartnerPost.PartnerPostMembers?.Any() == true)
            {
                foreach (var member in dto.PartnerPost.PartnerPostMembers)
                {
                    // For existing members, preserve creation date; for new ones, set current time
                    if (member.CreatedAt == default) member.CreatedAt = DateTime.Now;
                    member.UpdatedAt = DateTime.Now;
                    member.Status = "Active";
                    member.PartnerFindingPostId = dto.PartnerPost.PartnerFindingPostId;
                }

                _logger.LogInformation(
                    $"Updating partner post {dto.PartnerPost.PartnerFindingPostId} with {dto.PartnerPost.PartnerPostMembers.Count} team members");
            }
            else
            {
                _logger.LogInformation(
                    $"Updating partner post {dto.PartnerPost.PartnerFindingPostId} without team members");
            }

            // Call the update API endpoint
            var response = await _apiResponse.PutTAsync<PartnerFindingPostDTO, PartnerFindingPostDTO>(
                $"api/PartnerFinding/{dto.PartnerPost.PartnerFindingPostId}", dto.PartnerPost);

            if (response?.IsSuccess == true)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Partner finding post updated successfully!";
                _logger.LogInformation(
                    $"Partner finding post updated successfully with ID: {dto.PartnerPost.PartnerFindingPostId}");
                dto.PartnerPost.PartnerPostMembers = new List<PartnerPostMemberDTO>();
                return View(dto);
            }

            _logger.LogWarning(
                $"Failed to update PartnerFindingPost {dto.PartnerPost.PartnerFindingPostId}. Response: {response?.Message}");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to update partner finding post. Please try again.";
            await ReloadEditViewModelDataAsync(dto, currentUserId);
            return View(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                $"Error occurred while updating PartnerFindingPost {dto.PartnerPost?.PartnerFindingPostId}");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred. Please try again later.";
            await ReloadEditViewModelDataAsync(dto, currentUserId);
            return View(dto);
        }
    }

    private async Task ReloadEditViewModelDataAsync(CreatePartnerViewModels dto, int currentUserId)
    {
        try
        {
            var acceptedFriends = await GetAcceptedFriendsAsync(currentUserId) ?? new List<UserDTO>();
            var responseUser = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{currentUserId}");

            dto.Users = acceptedFriends;
            dto.User = responseUser.Result ?? new UserDTO();

            _logger.LogInformation($"Reloaded view model data for edit with {acceptedFriends.Count} friends");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reloading edit view model data");
            dto.Users = new List<UserDTO>();
            dto.User = new UserDTO();
        }
    }

    public async Task<IActionResult> CreateUser()
    {
        try
        {
            var currentUserId = GetUserId();
            if (currentUserId == 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Please login to create a partner finding post.";
                return RedirectToAction("Login", "Auth");
            }

            var acceptedFriends = await GetAcceptedFriendsAsync(currentUserId) ?? new List<UserDTO>();
            var responseUser = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{currentUserId}");
            var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
            var responseMajor = await _apiResponse.GetTAsync<List<MajorDTO>>("api/major");

            var dto = new CreatePartnerViewModels
            {
                PartnerPost = new PartnerFindingPostDTO
                {
                    Status = "Active",
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.Now
                },
                Users = acceptedFriends,
                User = responseUser.Result ?? new UserDTO(),
                Campus = responseCampus.Result ?? new List<CampusDTO>(),
                Major = responseMajor.Result ?? new List<MajorDTO>()
            };

            _logger.LogInformation($"Loaded {acceptedFriends.Count} friends for user {currentUserId}");
            return View(dto);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while loading create partner finding post page");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load the page. Please try again.";
            return RedirectToAction("IndexUser");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser(CreatePartnerViewModels dto)
    {
        var currentUserId = GetUserId();
        if (currentUserId == 0)
        {
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please login to create a partner finding post.";
            return RedirectToAction("Login", "Auth");
        }

        var userValidationKeys = ModelState.Keys.Where(k => k.StartsWith("User.")).ToList();
        foreach (var key in userValidationKeys)
            ModelState.Remove(key);

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Model validation failed");
            await ReloadViewModelDataAsync(dto, currentUserId);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Please check the information entered.";
            return View(dto);
        }

        try
        {
            // Set additional properties
            dto.PartnerPost.CreatedBy = currentUserId;
            dto.PartnerPost.CreatedAt = DateTime.Now;
            dto.PartnerPost.UpdatedAt = DateTime.Now;
            dto.PartnerPost.IsDeleted = false;

            // Set team member properties if any
            if (dto.PartnerPost.PartnerPostMembers?.Any() == true)
            {
                foreach (var member in dto.PartnerPost.PartnerPostMembers)
                {
                    member.CreatedAt = DateTime.Now;
                    member.UpdatedAt = DateTime.Now;
                    member.Status = "Active";
                }

                _logger.LogInformation(
                    $"Creating partner post with {dto.PartnerPost.PartnerPostMembers.Count} team members");
            }
            else
            {
                _logger.LogInformation("Creating partner post without team members");
            }

            var response = await _apiResponse.PostTAsync<PartnerFindingPostDTO, PartnerFindingPostDTO>(
                "api/PartnerFinding/CreateWithListMember", dto.PartnerPost);

            if (response?.IsSuccess == true)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Partner finding post created successfully!";
                _logger.LogInformation(
                    $"Partner finding post created successfully with ID: {response.Result?.PartnerFindingPostId}");
                return View(dto);
            }

            _logger.LogWarning($"Failed to create PartnerFindingPost. Response: {response?.Message}");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to create partner finding post. Please try again.";
            await ReloadViewModelDataAsync(dto, currentUserId);
            return View(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating PartnerFindingPost");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred. Please try again later.";
            await ReloadViewModelDataAsync(dto, currentUserId);
            return View(dto);
        }
    }

    private async Task ReloadViewModelDataAsync(CreatePartnerViewModels dto, int currentUserId)
    {
        try
        {
            dto.Users = await GetAcceptedFriendsAsync(currentUserId);
            var responseUser = await _apiResponse.GetTAsync<UserDTO>($"api/user/profile/{currentUserId}");
            var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
            var responseMajor = await _apiResponse.GetTAsync<List<MajorDTO>>("api/major");
            dto.User = responseUser.Result ?? new UserDTO();
            dto.Campus = responseCampus.Result ?? new List<CampusDTO>();
            dto.Major = responseMajor.Result ?? new List<MajorDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reloading view model data");
            dto.Users = new List<UserDTO>();
            dto.User = new UserDTO();
            dto.Campus = new List<CampusDTO>();
            dto.Major = new List<MajorDTO>();
        }
    }

    public async Task<IActionResult> DetailUser(long id)
    {
        return await GetDetailView(id, "IndexUser");
    }

    [HttpGet]
    public async Task<IActionResult> DetailAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "PartnerManagement";
            var userId = GetUserId();

            var response = await _apiResponse.GetTAsync<PartnerFindingPostDTO>($"api/PartnerFinding/{id}");
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/User");

            // Trường hợp API không phản hồi
            if (response == null)
            {
                _logger.LogWarning("Response is null for Partner Finding Post ID: {PostId}", id);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Service not available.";
                return RedirectToAction("IndexAdmin", "PartnerFindingPost");
            }

            // Trường hợp API trả về thành công
            if (response.IsSuccess && response.Result != null)
            {
                var post = new PartnerFindingViewDetailModel
                {
                    CurrentUserID = userId,
                    PartnerFindingPost = response.Result,
                    Users = responseUser?.IsSuccess == true ? responseUser.Result : new List<UserDTO>()
                };

                _logger.LogInformation("Successfully retrieved Partner Finding Post details with ID: {PostId}", id);
                return View("DetailAdmin", post);
            }

            // Trường hợp API trả về thất bại
            _logger.LogWarning("Partner Finding Post not found with ID: {PostId}. Message: {Message}", id, response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Partner finding post not found.";
            return RedirectToAction("IndexAdmin", "PartnerFindingPost");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving Partner Finding Post details with ID: {PostId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while retrieving partner finding post details.";
            return RedirectToAction("IndexAdmin", "PartnerFindingPost");
        }
    }

    private async Task<IActionResult> GetDetailView(long id, string indexAction)
    {
        try
        {
            var currentUserId = GetUserId();
            var responsePost = await _apiResponse.GetTAsync<PartnerFindingPostDTO>($"api/PartnerFinding/{id}");
            var responseUsers = await _apiResponse.GetTAsync<List<UserDTO>>("api/User");

            if (responsePost?.IsSuccess == true && responseUsers?.IsSuccess == true)
            {
                var viewModel = new PartnerFindingViewDetailModel
                {
                    PartnerFindingPost = responsePost.Result ?? new PartnerFindingPostDTO(),
                    Users = responseUsers.Result ?? new List<UserDTO>(),
                    CurrentUserID = currentUserId
                };

                ViewBag.CurrentUserId = currentUserId;

                return View(viewModel);
            }

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Partner finding post not found.";
            return RedirectToAction(indexAction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error occurred while loading partner finding post detail {id}");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load post details.";
            return RedirectToAction(indexAction);
        }
    }

    public async Task<IActionResult> IndexUser(string searchTerm, string campus, string timeFilter, int page = 1)
    {
        try
        {
            var responsePost = await _apiResponse.GetTAsync<List<PartnerFindingPostDTO>>("api/PartnerFinding");
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/User");
            var responseCampus = await _apiResponse.GetTAsync<List<CampusDTO>>("api/campus");
            var responseMajor = await _apiResponse.GetTAsync<List<MajorDTO>>("api/major");

            if (responsePost?.IsSuccess != true || responseUser?.IsSuccess != true)
            {
                _logger.LogWarning("Failed to load partner finding posts or users");
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Unable to load posts or users.";
                return View(new IndexPartnerPostViewModel());
            }

            var posts = responsePost.Result ?? new List<PartnerFindingPostDTO>();

            _logger.LogInformation(
                $"Search parameters - searchTerm: '{searchTerm}', campus: '{campus}', timeFilter: '{timeFilter}'");
            // Apply search filter
            if (!string.IsNullOrEmpty(searchTerm))
                posts = posts.Where(p =>
                    (p.Title?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (p.Description?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (p.Requirements?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false)
                ).ToList();

            // Apply campus filter
            var campusMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Ha Noi", "FPT University Hanoi" },
                { "TP.Ho Chi Minh", "FPT University Ho Chi Minh City" },
                { "Da Nang", "FPT University Da Nang" },
                { "Can Tho", "FPT University Can Tho" },
                { "Quy Nhon", "FPT University Quy Nhon" }
            };

            if (!string.IsNullOrEmpty(campus) && campus != "all" && campusMapping.ContainsKey(campus))
            {
                var campusName = campusMapping[campus];
                var campusObj = responseCampus.Result?.FirstOrDefault(c =>
                    c.CampusName.Equals(campusName, StringComparison.OrdinalIgnoreCase));

                if (campusObj != null)
                    posts = posts.Where(p => p.CampusId == campusObj.CampusId).ToList();
            }


            // Apply time filter (nếu cần thiết)
            if (!string.IsNullOrEmpty(timeFilter) && timeFilter != "all")
            {
                var now = DateTime.Now;
                switch (timeFilter.ToLower())
                {
                    case "today":
                        posts = posts.Where(p => p.CreatedAt?.Date == now.Date).ToList();
                        break;
                    case "week":
                        var startOfWeek = now.AddDays(-(int)now.DayOfWeek);
                        posts = posts.Where(p => p.CreatedAt >= startOfWeek).ToList();
                        break;
                    case "month":
                        var startOfMonth = new DateTime(now.Year, now.Month, 1);
                        posts = posts.Where(p => p.CreatedAt >= startOfMonth).ToList();
                        break;
                }
            }

            // Pagination
            const int pageSize = 10;
            var totalPosts = posts.Count;
            var totalPages = (int)Math.Ceiling((double)totalPosts / pageSize);

            posts = posts
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var dto = new IndexPartnerPostViewModel
            {
                userId = GetUserId(),
                Post = posts,
                Users = responseUser.Result ?? new List<UserDTO>(),
                Campus = responseCampus.Result ?? new List<CampusDTO>(),
                Major = responseMajor.Result ?? new List<MajorDTO>()
            };

            // Pass filter values to view
            ViewData["searchTerm"] = searchTerm;
            ViewBag.SelectedCampus = campus;
            ViewBag.TimeFilter = timeFilter;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.SearchTerm = searchTerm;

            return View(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while loading partner finding posts");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load posts.";
            return View(new IndexPartnerPostViewModel());
        }
    }

    public async Task<IActionResult> IndexAdmin(int page = 1, int limit = 5)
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

    [HttpGet]
    public async Task<IActionResult> EditAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "PartnerManagement";

            var response = await _apiResponse.GetTAsync<PartnerFindingPostDTO>($"api/PartnerFinding/{id}");
            var responseUser = await _apiResponse.GetTAsync<List<UserDTO>>("api/User");

            if (response == null)
            {
                _logger.LogWarning("Response is null while loading Partner Finding Post edit form. ID: {PostId}", id);
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Service not available.";
                return RedirectToAction("IndexAdmin");
            }

            if (response.IsSuccess && response.Result != null)
            {
                var model = new PartnerFindingViewDetailModel
                {
                    PartnerFindingPost = response.Result,
                    Users = responseUser?.IsSuccess == true ? responseUser.Result : new List<UserDTO>(),
                    CurrentUserID = GetUserId()
                };

                return View(model);
            }

            _logger.LogWarning("Partner Finding Post not found. ID: {PostId}. Message: {Message}", id, response.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response.Message ?? "Partner finding post not found.";
            return RedirectToAction("IndexAdmin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while loading edit form for Partner Finding Post ID: {PostId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return RedirectToAction("IndexAdmin");
        }
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAdmin(PartnerFindingViewDetailModel model)
    {
        var post = model.PartnerFindingPost;

        _logger.LogInformation("EditAdmin called for PartnerFindingPostId: {PostId}, IsDeleted: {IsDeleted}, Status: {Status}",
            post.PartnerFindingPostId, post.IsDeleted, post.Status);

        try
        {
            ViewBag.ActivePage = "PartnerManagement";

            if (post.PartnerFindingPostId <= 0)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "Invalid Partner Finding Post ID.";
                return View(model);
            }

            var dto = new EditAdminPartnerFindingPostDTO
            {
                PartnerFindingPostId = post.PartnerFindingPostId,
                IsDeleted = post.IsDeleted,
            };

            var response = await _apiResponse.PutTAsync<EditAdminPartnerFindingPostDTO, object>(
                $"api/PartnerFinding/admin/{post.PartnerFindingPostId}", dto
            );

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully updated PartnerFindingPost (ID: {PostId})", post.PartnerFindingPostId);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Partner finding post has been updated successfully!";
                return RedirectToAction("IndexAdmin");
            }

            _logger.LogWarning("Failed to update PartnerFindingPost. ID: {PostId}, Message: {Message}",
                post.PartnerFindingPostId, response?.Message);

            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Failed to update partner finding post.";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating PartnerFindingPost ID: {PostId}", post.PartnerFindingPostId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An unexpected error occurred.";
            return View(model);
        }
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(long id)
    {
        try
        {
            var response = await _apiResponse.DeleteTAsync<string>($"api/PartnerFinding/{id}");

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted partner finding post with ID {PostId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Partner finding post deleted successfully!";
                return RedirectToAction("IndexUser");
            }

            _logger.LogWarning("Failed to delete partner finding post with ID {PostId}: {Message}", id,
                response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to delete partner finding post.";
            return RedirectToAction("DetailUser", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting PartnerFindingPost ID: {PostId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to delete partner finding post.";
            return RedirectToAction("DeleteUser", new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdmin(long id)
    {
        try
        {
            ViewBag.ActivePage = "PartnerManagement";
            var response = await _apiResponse.DeleteTAsync<string>($"api/PartnerFinding/{id}");

            if (response?.IsSuccess == true)
            {
                _logger.LogInformation("Successfully deleted partner finding post with ID {PostId}", id);
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Partner finding post deleted successfully!";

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

            _logger.LogWarning("Failed to delete partner finding post with ID {PostId}: {Message}", id,
                response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = response?.Message ?? "Unable to delete partner finding post.";
            return RedirectToAction("DetailAdmin", new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting PartnerFindingPost ID: {PostId}", id);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to delete partner finding post.";
            return RedirectToAction("DetailAdmin", new { id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? requirements, string? status, long? createdBy,
        bool? isDeleted = false)
    {
        try
        {
            var queryParams = new List<string>();

            if (!string.IsNullOrWhiteSpace(requirements))
                queryParams.Add($"requirements={Uri.EscapeDataString(requirements)}");

            if (!string.IsNullOrWhiteSpace(status))
                queryParams.Add($"status={Uri.EscapeDataString(status)}");

            if (createdBy.HasValue)
                queryParams.Add($"createdBy={createdBy.Value}");

            if (isDeleted.HasValue)
                queryParams.Add($"isDeleted={isDeleted.Value.ToString().ToLower()}");

            var queryString = string.Join("&", queryParams);
            var url = $"api/PartnerFinding/search?{queryString}";

            var response = await _apiResponse.GetTAsync<List<PartnerFindingPostDTO>>(url);

            if (response == null || !response.IsSuccess || response.Result == null)
            {
                _logger.LogError("Cannot search posts: {Message}", response?.Message ?? "Unknown error");
                ViewBag.ErrorMessage = response?.Message ?? "Cannot search posts.";
                return View("IndexAdmin",
                    new PartnerFindingViewIndexDTO { ListPartnerFindingPosts = new List<PartnerFindingPostDTO>() });
            }

            return View("IndexAdmin", new PartnerFindingViewIndexDTO
            {
                ListPartnerFindingPosts = response.Result,
                Pagination = new PaginationDTO { Page = 1, TotalPages = 1 }, // can be adjusted if needed
                UserId = GetUserId()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when searching posts.");
            return View("IndexAdmin", new PartnerFindingViewIndexDTO
            {
                ListPartnerFindingPosts = new List<PartnerFindingPostDTO>(),
                Pagination = new PaginationDTO { Page = 1, TotalPages = 1 }
            });
        }
    }
}