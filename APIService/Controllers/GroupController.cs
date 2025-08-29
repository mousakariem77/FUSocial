using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

[Route("api/[controller]")]
[ApiController]
public class GroupController : ControllerBase
{
    private readonly FileService _fileService;
    private readonly IGroupMemberService _groupMemberService;
    private readonly IGroupService _groupService;
    private readonly ILogger<GroupController> _logger;
    private readonly IPostService _postService;
    private readonly TokenService _tokenService;

    public GroupController(IGroupService groupService, IGroupMemberService groupMemberService,
        TokenService tokenService, FileService fileService, ILogger<GroupController> logger,
        IPostService postService)
    {
        _groupService = groupService;
        _groupMemberService = groupMemberService;
        _fileService = fileService;
        _tokenService = tokenService;
        _postService = postService;
        _logger = logger;
    }

    private int? GetTokenFromHeader()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            return _tokenService.GetIdFromToken(token);
        }

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllGroups()
    {
        try
        {
            _logger.LogInformation("Fetching all groups...");
            var groups = await _groupService.GetAllGroupsService();

            var groupDTOs = groups.Select(group => new GroupDTO
            {
                GroupId = group.GroupId,
                Name = group.Name,
                Description = group.Description,
                IsActive = group.IsActive,
                PrivacyLevel = group.PrivacyLevel,
                MediaUrl = group.MediaUrl,
                CreatedAt = group.CreatedAt,
                UpdatedAt = group.UpdatedAt,
                IsDeleted = group.IsDeleted,
                CreatedBy = group.CreatedBy
            }).ToList();

            _logger.LogInformation("Successfully retrieved all groups.");
            return Ok(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = true,
                Result = groupDTOs,
                Message = "Successfully retrieved group list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve group list.");
            return BadRequest(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the group list."
            });
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetGroupsByUserId(long userId)
    {
        try
        {
            _logger.LogInformation("Fetching groups for user ID: {UserId}", userId);
            var groups = await _groupService.GetGroupsOfUserService(userId);

            if (groups.Count == 0)
            {
                _logger.LogWarning("No groups found for user ID: {UserId}", userId);
                return Ok(new ResponseDTO<List<GroupDTO>>
                {
                    IsSuccess = true,
                    Result = new List<GroupDTO>(),
                    Message = "No groups found for this user."
                });
            }

            var groupDTOs = groups.Select(group => new GroupDTO
            {
                GroupId = group.GroupId,
                Name = group.Name,
                Description = group.Description,
                IsActive = group.IsActive,
                PrivacyLevel = group.PrivacyLevel,
                MediaUrl = group.MediaUrl,
                CreatedAt = group.CreatedAt,
                UpdatedAt = group.UpdatedAt,
                IsDeleted = group.IsDeleted,
                CreatedBy = group.CreatedBy,

                UserFullName = group.CreatedByNavigation?.FullName ?? "",
                UserProfilePicture = group.CreatedByNavigation?.ProfilePicture ?? "",
                UserEmail = group.CreatedByNavigation?.Email ?? ""
            }).ToList();


            _logger.LogInformation("Successfully retrieved groups for user ID: {UserId}", userId);
            return Ok(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = true,
                Result = groupDTOs,
                Message = "Successfully retrieved groups for the user."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve groups for user ID: {UserId}", userId);
            return BadRequest(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the user's groups."
            });
        }
    }

    //Dùng để phân trang
    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllGroupsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching groups with pagination...");

            // Đảm bảo limit không quá lớn để tránh lỗi hoặc tải quá tải
            if (limit > 100) limit = 100; // Giới hạn tối đa là 100 items mỗi trang

            // Tính toán OFFSET từ page và limit
            var offset = (page - 1) * limit;

            // Gọi service để lấy danh sách groups với phân trang
            var groups = await _groupService.GetGroupsWithPaginationService(offset, limit);

            var groupDTOs = groups.Select(x => new GroupDTO
            {
                GroupId = x.group.GroupId,
                Name = x.group.Name,
                Description = x.group.Description,
                IsActive = x.group.IsActive,
                PrivacyLevel = x.group.PrivacyLevel,
                CreatedAt = x.group.CreatedAt,
                MediaUrl = x.group.MediaUrl,
                UpdatedAt = x.group.UpdatedAt,
                IsDeleted = x.group.IsDeleted,
                CreatedBy = x.group.CreatedBy,

                UserFullName = x.creator.FullName,
                UserEmail = x.creator.Email,
                UserProfilePicture = x.creator.ProfilePicture // nếu có
            }).ToList();


            // Lấy tổng số Groups để tính toán số trang
            var totalItems = await _groupService.GetTotalGroupsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved groups with pagination.");

            return Ok(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = true,
                Result = groupDTOs,
                Message = "Successfully retrieved group list.",
                Pagination = new PaginationDTO
                {
                    Page = page,
                    Limit = limit,
                    TotalItems = totalItems,
                    TotalPages = totalPages
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve group list with pagination.");
            return BadRequest(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the group list."
            });
        }
    }


    [HttpGet("{groupId}")]
    public async Task<IActionResult> GetGroupById(long groupId)
    {
        try
        {
            if (groupId <= 0)
            {
                _logger.LogWarning("Invalid group ID: {GroupId}", groupId);
                return BadRequest(new ResponseDTO<GroupDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid group ID.",
                    Result = null
                });
            }

            _logger.LogInformation("Fetching group with ID: {GroupId}", groupId);
            var group = await _groupService.GetGroupByIdService(groupId);

            _logger.LogInformation("Successfully retrieved group with ID: {GroupId}", groupId);
            return Ok(new ResponseDTO<GroupDTO>
            {
                IsSuccess = true,
                Result = new GroupDTO
                {
                    GroupId = group.GroupId,
                    Name = group.Name,
                    Description = group.Description,
                    IsActive = group.IsActive,
                    PrivacyLevel = group.PrivacyLevel,
                    CreatedAt = group.CreatedAt,
                    MediaUrl = group.MediaUrl,
                    UpdatedAt = group.UpdatedAt,
                    IsDeleted = group.IsDeleted,
                    CreatedBy = group.CreatedBy
                },
                Message = "Successfully retrieved group information."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Group not found with ID: {GroupId}", groupId);
            return BadRequest(new ResponseDTO<GroupDTO>
            {
                IsSuccess = false,
                Message = "Group not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving group information.");
            return BadRequest(new ResponseDTO<GroupDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while retrieving group information.",
                Result = null
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup(GroupDTO groupDto)
    {
        try
        {
            var userId = GetTokenFromHeader();
            _logger.LogInformation("Received request to create group by userId: {UserId}", userId);
            if (userId == null || userId <= 0)
            {
                _logger.LogWarning("Unauthorized attempt to create group.");
                return Unauthorized(new ResponseDTO<GroupDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid user ID.",
                    Result = null
                });
            }

            if (groupDto == null)
            {
                _logger.LogWarning("Received null group data.");
                return BadRequest(new ResponseDTO<GroupDTO>
                {
                    IsSuccess = false,
                    Message = "Invalid group data.",
                    Result = null
                });
            }

            _logger.LogInformation("Creating new group: {Name} by userId: {UserId}", groupDto.Name, userId);
            string img = null;
            if (groupDto.File != null && groupDto.File.Length > 0)
                img = await _fileService.UploadImageAsync(groupDto.File);

            var group = new Group
            {
                GroupId = groupDto.GroupId,
                Name = groupDto.Name,
                Description = groupDto.Description,
                MediaUrl = img,
                IsActive = groupDto.IsActive,
                PrivacyLevel = groupDto.PrivacyLevel,
                CreatedAt = DateTime.Now,
                CreatedBy = userId.Value
            };

            await _groupService.CreateGroupService(group);

            _logger.LogInformation("Group created successfully with ID: {GroupId}", group.GroupId);
            return Ok(new ResponseDTO<GroupDTO>
            {
                IsSuccess = true,
                Message = "Group created successfully.",
                Result = groupDto
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating the group.");
            return BadRequest(new ResponseDTO<GroupDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while creating the group.",
                Result = null
            });
        }
    }

    [HttpPut]
    public async Task<IActionResult> UpdateGroup([FromBody] GroupDTO groupDto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            _logger.LogInformation("Updating group with ID: {GroupId}", groupDto.GroupId);

            var group = await _groupService.GetGroupByIdService(groupDto.GroupId);

            if (group == null)
                return NotFound(new ResponseDTO<GroupDTO>
                {
                    IsSuccess = false,
                    Message = "Group not found with the provided ID.",
                    Result = null
                });

            group.Name = groupDto.Name;
            group.Description = groupDto.Description;
            group.IsActive = groupDto.IsActive;
            group.IsDeleted = groupDto.IsDeleted;
            group.PrivacyLevel = groupDto.PrivacyLevel;
            group.UpdatedAt = DateTime.Now;

            await _groupService.UpdateGroupService(group);

            _logger.LogInformation("Group updated successfully with ID: {GroupId}", groupDto.GroupId);
            return Ok(new ResponseDTO<GroupDTO>
            {
                IsSuccess = true,
                Result = groupDto,
                Message = "Group updated successfully."
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Group not found with ID: {GroupId}", groupDto.GroupId);
            return NotFound(new ResponseDTO<GroupDTO>
            {
                IsSuccess = false,
                Message = "Group not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while updating the group.");
            return StatusCode(500, new ResponseDTO<GroupDTO>
            {
                IsSuccess = false,
                Message = "An error occurred while updating the group.",
                Result = null
            });
        }
    }

    [HttpDelete("{groupId}")]
    public async Task<IActionResult> DeleteGroup(long groupId)
    {
        try
        {
            var userId = GetTokenFromHeader();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized attempt to delete group.");
                return Unauthorized(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Authentication required.",
                    Result = null
                });
            }


            var group = await _groupService.GetGroupByIdService(groupId);
            if (group == null)
                return NotFound(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Group not found.",
                    Result = null
                });

            // Get group member to check if user is admin
            var groupMember = await _groupMemberService.GetGroupMemberByUserAndGroupAsync(userId.Value, groupId);
            if (groupMember == null || groupMember.Role?.ToLower() != "admin")
            {
                _logger.LogWarning("User {UserId} attempted to delete group {GroupId} without admin permission.",
                    userId, groupId);
                return BadRequest(new ResponseDTO<string>
                {
                    IsSuccess = false,
                    Message = "Only group admins can delete the group.",
                    Result = null
                });
            }

            _logger.LogInformation("Admin {UserId} is deleting group with ID: {GroupId}", userId, groupId);
            await _groupService.DeleteGroupService(groupId);

            _logger.LogInformation("Group soft deleted successfully with ID: {GroupId}", groupId);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Group deleted successfully.",
                Result = null
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogError(ex, "Group not found with ID: {GroupId}", groupId);
            return NotFound(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Group not found with the provided ID.",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while deleting the group with ID: {GroupId}", groupId);
            return StatusCode(500, new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "An error occurred while deleting the group.",
                Result = null
            });
        }
    }

    [HttpGet("group/{groupId}")]
    public async Task<IActionResult> GetPostsByGroup(long groupId, int page = 1, int limit = 10)
    {
        try
        {
            var userId = GetTokenFromHeader();
            if (!userId.HasValue)
                return Unauthorized(new { success = false, message = "User not authenticated" });

            // Kiểm tra xem group có tồn tại không
            var group = await _groupService.GetGroupByIdService(groupId);
            if (group == null)
                return NotFound(new { success = false, message = "Group not found" });

            // Kiểm tra quyền truy cập group (nếu cần)
            // Tạm thời cho phép tất cả user xem posts public group

            // Lấy posts của group với phân trang
            var posts = await _postService.GetPostsByGroupIdAsync(groupId, page, limit);

            // Chuyển đổi sang PostViewModel
            var postViewModels = posts?.Select(post => new PostViewModel
            {
                PostId = post.PostId,
                UserId = post.UserId,
                UserFullName = post.User?.FullName ?? "Người dùng",
                UserProfilePicture = post.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = post.GroupId,
                Content = post.Content ?? string.Empty,
                CustomContent = post.CustomContent ?? string.Empty,
                MediaUrl = post.PostImages?.FirstOrDefault(pi => pi.IsPrimary.Value)?.ImageUrl ??
                           post.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                ImageUrls = post.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                AccessModifier = post.AccessModifier ?? "Public",
                LikeCount = post.LikeCount ?? 0,
                CommentCount = post.Comments?.Count ?? 0,
                ShareCount = post.InverseSharedPost?.Count ?? 0,
                SharedPostId = post.SharedPostId,
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow,
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow,

                // Thông tin bài viết gốc nếu là bài chia sẻ
                OriginalPost = post.SharedPost != null
                    ? new SharedPostInfo
                    {
                        PostId = post.SharedPost.PostId,
                        UserId = post.SharedPost.UserId,
                        UserFullName = post.SharedPost.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.SharedPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                        Content = post.SharedPost.Content ?? string.Empty,
                        MediaUrl = post.SharedPost.PostImages?.FirstOrDefault(pi => pi.IsPrimary.Value)?.ImageUrl ??
                                   post.SharedPost.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                        ImageUrls =
                            post.SharedPost.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                        CreatedAt = post.SharedPost.CreatedAt ?? DateTime.UtcNow
                    }
                    : null,

                // Comments
                Comments = post.Comments?.Select(c => new CommentBasicInfo
                {
                    CommentId = c.CommentId,
                    Content = c.Content ?? string.Empty,
                    UserId = c.UserId,
                    UserFullName = c.User?.FullName ?? "Người dùng",
                    UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar.jpg",
                    CreatedAt = c.CreatedAt ?? DateTime.UtcNow
                }).ToList() ?? new List<CommentBasicInfo>()
            }).ToList() ?? new List<PostViewModel>();

            return Ok(new { success = true, message = "Group posts retrieved successfully", data = postViewModels });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving group posts");
            return StatusCode(500,
                new { success = false, message = "Error retrieving group posts", details = ex.Message });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchGroups(
      [FromQuery] string? keyword,
      [FromQuery] bool? isActive = null,
      [FromQuery] string? privacyLevel = null,
      [FromQuery] bool? isDeleted = false,
      [FromQuery] int page = 1,
      [FromQuery] int limit = 10)
    {
        try
        {
            _logger.LogInformation("Searching groups with keyword: {Keyword}", keyword);

            var groups = await _groupService.SearchGroupsService(
                keyword, isActive, privacyLevel, isDeleted, page, limit);

            var groupDTOs = groups.Select(g => new GroupDTO
            {
                GroupId = g.group.GroupId,
                Name = g.group.Name,
                Description = g.group.Description,
                IsActive = g.group.IsActive,
                PrivacyLevel = g.group.PrivacyLevel,
                CreatedAt = g.group.CreatedAt,
                UpdatedAt = g.group.UpdatedAt,
                IsDeleted = g.group.IsDeleted,
                CreatedBy = g.group.CreatedBy,
                MediaUrl = g.group.MediaUrl,

                UserFullName = g.creator.FullName,
                UserEmail = g.creator.Email,
                UserProfilePicture = g.creator.ProfilePicture
            }).ToList();

            return Ok(new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = true,
                Message = "Search successful.",
                Result = groupDTOs
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching groups.");
            return StatusCode(500, new ResponseDTO<List<GroupDTO>>
            {
                IsSuccess = false,
                Message = "An error occurred while searching groups.",
                Result = null
            });
        }
    }

    [HttpPut("delete_status")]
    public async Task<IActionResult> UpdateIsDeleted([FromQuery] long groupId, [FromQuery] bool isDeleted)
    {
        try
        {
            if (groupId <= 0)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Invalid User ID.",
                    Result = null
                });

            var group = await _groupService.GetGroupByIdService(groupId);
            if (group == null)
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = $"Group with ID {groupId} not found.",
                    Result = null
                });

            group.IsDeleted = isDeleted;
            group.UpdatedAt = DateTime.UtcNow;

            var result = await _groupService.UpdateGroupService(group);
            if (result == null)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Failed to update user status.",
                    Result = null
                });

            _logger.LogInformation("Group ID {groupId} status updated: IsDeleted = {IsDeleted}", groupId, isDeleted);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = $"User ID {groupId} has been updated. IsDeleted = {isDeleted}",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating IsDeleted for group ID {UserId}", groupId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "An unexpected error occurred.",
                Result = null
            });
        }
    }

}