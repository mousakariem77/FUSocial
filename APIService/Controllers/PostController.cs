using APIService.DTO;
using APIService.Services;
using Library.Repository.Interface;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostController : ControllerBase
{
    private readonly IDocumentService _documentService;
    private readonly IEventService _eventService;
    private readonly FileService _fileService;
    private readonly IGroupMemberService _groupMemberService;
    private readonly IGroupService _groupService;
    private readonly ILogger<PostController> _logger;
    private readonly INotificationRepository _notificationRepository;
    private readonly IPostImageService _postImageService;
    private readonly IPostService _postService;
    private readonly TokenService _tokenService;
    private readonly IUserService _userService;

    public PostController(
        IPostService postService,
        IPostImageService postImageService,
        IUserService userService,
        TokenService tokenService,
        IGroupService groupService,
        IGroupMemberService groupMemberService,
        FileService fileService,
        ILogger<PostController> logger,
        IEventService eventService,
        IDocumentService documentService,
        INotificationRepository notificationRepository
    )
    {
        _postService = postService;
        _postImageService = postImageService;
        _groupService = groupService;
        _groupMemberService = groupMemberService;
        _userService = userService;
        _tokenService = tokenService;
        _fileService = fileService;
        _logger = logger;
        _eventService = eventService;
        _documentService = documentService;
        _notificationRepository = notificationRepository;
    }

    // Helper method to get current user ID from token
    private int? GetCurrentUserId()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring(7);
            var currentUserId = _tokenService.GetIdFromToken(token);

            _logger.LogInformation("Extracted user ID from token: {UserId}", currentUserId);
            return currentUserId;
        }

        _logger.LogWarning("Authorization header missing or invalid.");
        return null;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllPosts()
    {
        try
        {
            var userId = GetCurrentUserId();

            var posts = await _postService.GetPostsWithAccessControlService(userId);

            var postViewModels = posts?.Select(post => new PostViewModel
            {
                PostId = post.PostId,
                UserId = post.UserId,
                UserFullName = post.User?.FullName ?? "Người dùng",
                UserProfilePicture = post.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = post.GroupId,
                Content = post.Content ?? string.Empty,
                CustomContent = post.CustomContent ?? string.Empty,
                MediaUrl = post.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                           post.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                ImageUrls = post.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                AccessModifier = post.AccessModifier ?? "Public",
                LikeCount = post.LikeCount ?? 0,
                CommentCount = post.Comments?.Count(c => c.IsDeleted != true) ?? 0,
                ShareCount = post.InverseSharedPost?.Count ?? 0,
                SharedPostId = post.SharedPostId,
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = post.UserId == userId,
                IsLikedByCurrentUser = userId.HasValue && (post.Likes?.Any(l => l.UserId == userId) ?? false),

                OriginalPost = post.SharedPost != null
                    ? new SharedPostInfo
                    {
                        PostId = post.SharedPost.PostId,
                        UserId = post.SharedPost.UserId,
                        UserFullName = post.SharedPost.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.SharedPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                        Content = post.SharedPost.Content ?? string.Empty,
                        MediaUrl = post.SharedPost.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                                   post.SharedPost.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                        ImageUrls =
                            post.SharedPost.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                        CreatedAt = post.SharedPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        Event = post.SharedPost.Event != null
                            ? new EventDTO
                            {
                                EventId = post.SharedPost.Event.EventId,
                                Name = post.SharedPost.Event.Name ?? string.Empty,
                                Description = post.SharedPost.Event.Description ?? string.Empty,
                                Type = post.SharedPost.Event.Type ?? string.Empty,
                                MediaUrl = post.SharedPost.Event.MediaUrl ?? string.Empty,
                                StartDate = post.SharedPost.Event.StartDate,
                                EndDate = post.SharedPost.Event.EndDate,
                                Location = post.SharedPost.Event.Location ?? string.Empty,
                                CreateAt = post.SharedPost.Event.CreateAt ?? DateTime.UtcNow,
                                UpdateAt = post.SharedPost.Event.UpdateAt ?? DateTime.UtcNow,
                                Status = post.SharedPost.Event.Status ?? "active",
                                IsDelete = post.SharedPost.Event.IsDelete,
                                IsActive = post.SharedPost.Event.IsActive,
                                CreatorFullName = post.SharedPost.Event.User?.FullName ?? "Người dùng",
                                CreatorProfilePicture = post.SharedPost.Event.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null,
                        Document = post.SharedPost.Document != null
                            ? new DocumentDTO
                            {
                                DocumentId = post.SharedPost.Document.DocumentId,
                                Title = post.SharedPost.Document.Title ?? string.Empty,
                                Description = post.SharedPost.Document.Description ?? string.Empty,
                                FilePath = post.SharedPost.Document.FilePath ?? string.Empty,
                                CreatedAt = post.SharedPost.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                                UpdatedAt = post.SharedPost.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                                Status = post.SharedPost.Document.Status ?? "active",
                                UserFullName = post.SharedPost.Document.User?.FullName ?? "Người dùng",
                                UserProfilePicture = post.SharedPost.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null
                    }
                    : null,

                Comments = post.Comments?.Select(c => new CommentBasicInfo
                {
                    CommentId = c.CommentId,
                    Content = c.Content ?? string.Empty,
                    UserId = c.UserId,
                    UserFullName = c.User?.FullName ?? "Người dùng",
                    UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar.jpg",
                    CreatedAt = c.CreatedAt ?? DateTime.UtcNow.AddHours(7)
                }).ToList() ?? new List<CommentBasicInfo>(),

                Event = post.Event != null
                    ? new EventDTO
                    {
                        EventId = post.Event.EventId,
                        Name = post.Event.Name ?? string.Empty,
                        Description = post.Event.Description ?? string.Empty,
                        Type = post.Event.Type ?? string.Empty,
                        MediaUrl = post.Event.MediaUrl ?? string.Empty,
                        StartDate = post.Event.StartDate,
                        EndDate = post.Event.EndDate,
                        Location = post.Event.Location ?? string.Empty,
                        CreateAt = post.Event.CreateAt ?? DateTime.UtcNow,
                        UpdateAt = post.Event.UpdateAt ?? DateTime.UtcNow,
                        Status = post.Event.Status ?? "active",
                        IsDelete = post.Event.IsDelete,
                        IsActive = post.Event.IsActive,
                        CreatorFullName = post.Event.User?.FullName ?? "Người dùng",
                        CreatorProfilePicture = post.Event.User?.ProfilePicture ?? "/img/avatar.jpg"
                    }
                    : null,

                Document = post.Document != null
                    ? new DocumentDTO
                    {
                        DocumentId = post.Document.DocumentId,
                        Title = post.Document.Title,
                        Description = post.Document.Description ?? string.Empty,
                        FileType = post.Document.FileType ?? string.Empty,
                        FilePath = post.Document.FilePath,
                        Visibility = post.Document.Visibility ?? "Public",
                        DownloadCount = post.Document.DownloadCount ?? 0,
                        CreatedAt = post.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        UpdatedAt = post.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                        Status = post.Document.Status ?? "active",
                        IsDeleted = post.Document.IsDeleted ?? false,
                        UserFullName = post.Document.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                    }
                    : null
            }).ToList() ?? new List<PostViewModel>();

            _logger.LogInformation("Posts retrieved successfully with access control, count: {Count}",
                postViewModels.Count);
            return Ok(new ResponseDTO<List<PostViewModel>>
            {
                Result = postViewModels,
                Message = "Posts retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving posts");
            return BadRequest(new ResponseDTO<List<PostViewModel>>
            {
                Result = null,
                Message = "Error retrieving posts",
                IsSuccess = false
            });
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetPostsByUser(long userId, int page = 1, int limit = 10)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var user = await _userService.GetUserByIdService(userId);
            if (user == null)
            {
                _logger.LogWarning("User not found: {UserId}", userId);
                return NotFound(new ResponseDTO<List<PostViewModel>>
                {
                    Result = null,
                    Message = "User not found",
                    IsSuccess = false
                });
            }

            var offset = (page - 1) * limit;

            var posts = await _postService.GetPostsByUserIdWithAccessControlService(userId, currentUserId, offset,
                limit);


            var postViewModels = posts?.Select(post => new PostViewModel
            {
                PostId = post.PostId,
                UserId = post.UserId,
                UserFullName = post.User?.FullName ?? "Người dùng",
                UserProfilePicture = post.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = post.GroupId,
                Content = post.Content ?? string.Empty,
                CustomContent = post.CustomContent ?? string.Empty,
                MediaUrl = post.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                           post.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                ImageUrls = post.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                AccessModifier = post.AccessModifier ?? "Public",
                LikeCount = post.LikeCount ?? 0,
                CommentCount = post.Comments?.Count ?? 0,
                ShareCount = post.InverseSharedPost?.Count ?? 0,
                SharedPostId = post.SharedPostId,
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = post.UserId == currentUserId,
                IsLikedByCurrentUser = currentUserId.HasValue && 
                                       (post.Likes?.Any(l => l.UserId == currentUserId.Value && l.Type == "post") ?? false),

                OriginalPost = post.SharedPost != null
                    ? new SharedPostInfo
                    {
                        PostId = post.SharedPost.PostId,
                        UserId = post.SharedPost.UserId,
                        UserFullName = post.SharedPost.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.SharedPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                        Content = post.SharedPost.Content ?? string.Empty,
                        MediaUrl = post.SharedPost.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                                   post.SharedPost.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                        ImageUrls =
                            post.SharedPost.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                        CreatedAt = post.SharedPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        Event = post.SharedPost.Event != null
                            ? new EventDTO
                            {
                                EventId = post.SharedPost.Event.EventId,
                                Name = post.SharedPost.Event.Name ?? string.Empty,
                                Description = post.SharedPost.Event.Description ?? string.Empty,
                                Type = post.SharedPost.Event.Type ?? string.Empty,
                                MediaUrl = post.SharedPost.Event.MediaUrl ?? string.Empty,
                                StartDate = post.SharedPost.Event.StartDate, // Giữ nguyên null nếu không có
                                EndDate = post.SharedPost.Event.EndDate, // Giữ nguyên null nếu không có
                                Location = post.SharedPost.Event.Location ?? string.Empty,
                                CreateAt = post.SharedPost.Event.CreateAt ?? DateTime.UtcNow,
                                UpdateAt = post.SharedPost.Event.UpdateAt ?? DateTime.UtcNow,
                                Status = post.SharedPost.Event.Status ?? "active",
                                IsDelete = post.SharedPost.Event.IsDelete,
                                IsActive = post.SharedPost.Event.IsActive,

                                CreatorFullName = post.SharedPost.Event.User?.FullName ?? "Người dùng",
                                CreatorProfilePicture = post.SharedPost.Event.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null,

                        Document = post.SharedPost.Document != null
                            ? new DocumentDTO
                            {
                                DocumentId = post.SharedPost.Document.DocumentId,
                                Title = post.SharedPost.Document.Title ?? string.Empty,
                                Description = post.SharedPost.Document.Description ?? string.Empty,
                                FileType = post.SharedPost.Document.FileType ?? string.Empty,
                                FilePath = post.SharedPost.Document.FilePath ?? string.Empty,
                                Visibility = post.SharedPost.Document.Visibility ?? "Public",
                                DownloadCount = post.SharedPost.Document.DownloadCount ?? 0,
                                CreatedAt = post.SharedPost.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                                UpdatedAt = post.SharedPost.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                                Status = post.SharedPost.Document.Status ?? "active",
                                IsDeleted = post.SharedPost.Document.IsDeleted ?? false,

                                UserFullName = post.SharedPost.Document.User?.FullName ?? "Người dùng",
                                UserProfilePicture = post.SharedPost.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null
                    }
                    : null,

                Comments = post.Comments?.Select(c => new CommentBasicInfo
                {
                    CommentId = c.CommentId,
                    Content = c.Content ?? string.Empty,
                    UserId = c.UserId,
                    UserFullName = c.User?.FullName ?? "Người dùng",
                    UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar.jpg",
                    CreatedAt = c.CreatedAt ?? DateTime.UtcNow.AddHours(7)
                }).ToList() ?? new List<CommentBasicInfo>(),

                // Chỉ tạo EventDTO khi thực sự có Event
                Event = post.Event != null
                    ? new EventDTO
                    {
                        EventId = post.Event.EventId,
                        Name = post.Event.Name ?? string.Empty,
                        Description = post.Event.Description ?? string.Empty,
                        Type = post.Event.Type ?? string.Empty,
                        MediaUrl = post.Event.MediaUrl ?? string.Empty,
                        StartDate = post.Event.StartDate, // Giữ nguyên null nếu không có
                        EndDate = post.Event.EndDate, // Giữ nguyên null nếu không có
                        Location = post.Event.Location ?? string.Empty,
                        CreateAt = post.Event.CreateAt ?? DateTime.UtcNow,
                        UpdateAt = post.Event.UpdateAt ?? DateTime.UtcNow,
                        Status = post.Event.Status ?? "active",
                        IsDelete = post.Event.IsDelete,
                        IsActive = post.Event.IsActive,

                        CreatorFullName = post.Event.User?.FullName ?? "Người dùng",
                        CreatorProfilePicture = post.Event.User?.ProfilePicture ?? "/img/avatar.jpg"
                    }
                    : null, // Trả về null thay vì object rỗng

                // Chỉ tạo DocumentDTO khi thực sự có Document
                Document = post.Document != null
                    ? new DocumentDTO
                    {
                        DocumentId = post.Document.DocumentId,
                        Title = post.Document.Title,
                        Description = post.Document.Description ?? string.Empty,
                        FileType = post.Document.FileType ?? string.Empty,
                        FilePath = post.Document.FilePath,
                        Visibility = post.Document.Visibility ?? "Public",
                        DownloadCount = post.Document.DownloadCount ?? 0,
                        CreatedAt = post.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        UpdatedAt = post.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                        Status = post.Document.Status ?? "active",
                        IsDeleted = post.Document.IsDeleted ?? false,

                        UserFullName = post.Document.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                    }
                    : null // Trả về null thay vì object rỗng
            }).ToList() ?? new List<PostViewModel>();

            _logger.LogInformation("User posts retrieved successfully: {UserId}, Count: {Count}", userId,
                postViewModels.Count);
            return Ok(new ResponseDTO<List<PostViewModel>>
            {
                Result = postViewModels,
                Message = "User posts retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user posts: {UserId}", userId);
            return BadRequest(new ResponseDTO<List<PostViewModel>>
            {
                Result = null,
                Message = "Error retrieving user posts",
                IsSuccess = false
            });
        }
    }

    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllPostsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching posts with pagination...");

            if (limit > 100) limit = 100;

            var offset = (page - 1) * limit;

            var posts = await _postService.GetPostsWithPaginationService(offset, limit);

            var postDTOs = posts.Select(post => new PostDTO
            {
                PostId = post.PostId,
                UserId = post.UserId,
                UserFullName = post.User?.FullName ?? "Người dùng",
                UserProfilePicture = post.User?.ProfilePicture ?? "/img/avatar.jpg",
                UserEmail = post.User?.Email ?? "Email",
                GroupId = post.GroupId,
                Content = post.Content ?? string.Empty,
                CustomContent = post.CustomContent ?? string.Empty,
                MediaUrl = post.MediaUrl ?? string.Empty,
                AccessModifier = post.AccessModifier ?? "Public",
                LikeCount = post.LikeCount ?? 0,
                SharedPostId = post.SharedPostId,
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                DeletedBy = post.DeletedBy,
                IsDeleted = post.IsDeleted,
                UpdatedBy = post.UpdatedBy,
            }).ToList();

            var totalItems = await _postService.GetTotalPostsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved posts with pagination.");

            return Ok(new ResponseDTO<List<PostDTO>>
            {
                IsSuccess = true,
                Result = postDTOs,
                Message = "Successfully retrieved post list.",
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
            _logger.LogError(ex, "Failed to retrieve post list with pagination.");
            return BadRequest(new ResponseDTO<List<PostDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the post list."
            });
        }
    }

    [HttpGet("{postId}")]
    public async Task<IActionResult> GetPostById(long postId)
    {
        var userId = GetCurrentUserId();
        try
        {
            var post = await _postService.GetPostByIdAsync(postId);
            if (post == null)
            {
                _logger.LogWarning("Post not found with id: {PostId}", postId);
                return NotFound(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });
            }

            var postImages = await _postImageService.GetPostImagesByPostIdService(postId);

            var postViewModel = new PostViewModel
            {
                PostId = post.PostId,
                UserId = post.UserId,
                UserFullName = post.User?.FullName ?? "Người dùng",
                UserProfilePicture = post.User?.ProfilePicture ?? "/img/avatar_main.jpg",
                GroupId = post.GroupId,
                Content = post.Content ?? string.Empty,
                CustomContent = post.CustomContent ?? string.Empty,
                MediaUrl = post.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                           post.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                ImageUrls = post.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                AccessModifier = post.AccessModifier ?? "Public",
                LikeCount = post.LikeCount ?? 0,
                CommentCount = post.Comments?.Count(c => c.IsDeleted != true) ?? 0,
                ShareCount = post.InverseSharedPost?.Count ?? 0,
                SharedPostId = post.SharedPostId,
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                DeletedBy = post.DeletedBy,
                IsDeleted = post.IsDeleted,
                UpdatedBy = post.UpdatedBy,
                OriginalPost = post.SharedPost != null
                    ? new SharedPostInfo
                    {
                        PostId = post.SharedPost.PostId,
                        UserId = post.SharedPost.UserId,
                        UserFullName = post.SharedPost.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.SharedPost.User?.ProfilePicture ?? "/img/avatar_main.jpg",
                        Content = post.SharedPost.Content ?? string.Empty,
                        MediaUrl = post.SharedPost.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                                   post.SharedPost.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                        ImageUrls =
                            post.SharedPost.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                        CreatedAt = post.SharedPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),

                        Event = post.SharedPost.Event != null && !post.SharedPost.Event.IsDelete
                            ? new EventDTO
                            {
                                EventId = post.SharedPost.Event.EventId,
                                Name = post.SharedPost.Event.Name ?? string.Empty,
                                Description = post.SharedPost.Event.Description ?? string.Empty,
                                Type = post.SharedPost.Event.Type ?? string.Empty,
                                MediaUrl = post.SharedPost.Event.MediaUrl ?? string.Empty,
                                StartDate = post.SharedPost.Event.StartDate,
                                EndDate = post.SharedPost.Event.EndDate,
                                Location = post.SharedPost.Event.Location ?? string.Empty,
                                CreateAt = post.SharedPost.Event.CreateAt ?? DateTime.UtcNow,
                                UpdateAt = post.SharedPost.Event.UpdateAt ?? DateTime.UtcNow,
                                Status = post.SharedPost.Event.Status ?? "active",
                                IsDelete = post.SharedPost.Event.IsDelete,
                                IsActive = post.SharedPost.Event.IsActive,
                                CreatorFullName = post.SharedPost.Event.User?.FullName ??
                                                  post.SharedPost.Event.CreateByAdmin?.FullName ?? string.Empty,
                                CreatorProfilePicture = post.SharedPost.Event.User?.ProfilePicture ??
                                                        post.SharedPost.Event.CreateByAdmin?.ProfilePicture ??
                                                        "/img/avatar_main.jpg"
                            }
                            : null,

                        Document = post.SharedPost.Document != null && post.SharedPost.Document.IsDeleted == false
                            ? new DocumentDTO
                            {
                                DocumentId = post.SharedPost.Document.DocumentId,
                                Title = post.SharedPost.Document.Title ?? string.Empty,
                                Description = post.SharedPost.Document.Description ?? string.Empty,
                                FileType = post.SharedPost.Document.FileType ?? string.Empty,
                                FilePath = post.SharedPost.Document.FilePath ?? string.Empty,
                                Visibility = post.SharedPost.Document.Visibility ?? "Public",
                                DownloadCount = post.SharedPost.Document.DownloadCount ?? 0,
                                CreatedAt = post.SharedPost.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                                UpdatedAt = post.SharedPost.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                                Status = post.SharedPost.Document.Status ?? "active",
                                IsDeleted = post.SharedPost.Document.IsDeleted ?? false,
                                UserFullName = post.SharedPost.Document.User?.FullName ?? "Người dùng",
                                UserProfilePicture = post.SharedPost.Document.User?.ProfilePicture ??
                                                     "/img/avatar_main.jpg"
                            }
                            : null
                    }
                    : null,

                // ✅ FIXED: Process comments with liked state
                Comments = post.Comments?.Where(c => c.IsDeleted != true).Select(c => new CommentBasicInfo
                {
                    CommentId = c.CommentId,
                    Content = c.Content ?? string.Empty,
                    UserId = c.UserId,
                    UserFullName = c.User?.FullName ?? "Người dùng",
                    UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar_main.jpg",
                    CreatedAt = c.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                    LikeCount = c.LikeCount ?? 0,
                    // ✅ CRITICAL: Check if current user liked this comment
                    IsLikedByCurrentUser = userId.HasValue &&
                                           (c.Likes?.Any(l => l.UserId == userId.Value && l.Type == "comment") ??
                                            false),
                    IsOwner = userId.HasValue && c.UserId == userId.Value
                }).ToList() ?? new List<CommentBasicInfo>(),

                Event = post.Event != null && !post.Event.IsDelete
                    ? new EventDTO
                    {
                        EventId = post.Event.EventId,
                        Name = post.Event.Name ?? string.Empty,
                        Description = post.Event.Description ?? string.Empty,
                        Type = post.Event.Type ?? string.Empty,
                        MediaUrl = post.Event.MediaUrl ?? string.Empty,
                        StartDate = post.Event.StartDate,
                        EndDate = post.Event.EndDate,
                        Location = post.Event.Location ?? string.Empty,
                        CreateAt = post.Event.CreateAt ?? DateTime.UtcNow,
                        UpdateAt = post.Event.UpdateAt ?? DateTime.UtcNow,
                        Status = post.Event.Status ?? "active",
                        IsDelete = post.Event.IsDelete,
                        IsActive = post.Event.IsActive,
                        CreatorFullName = post.Event.User?.FullName ??
                                          post.Event.CreateByAdmin?.FullName ?? string.Empty,
                        CreatorProfilePicture = post.Event.User?.ProfilePicture ??
                                                post.Event.CreateByAdmin?.ProfilePicture ?? "/img/avatar_main.jpg"
                    }
                    : null,

                Document = post.Document != null && post.Document.IsDeleted == false
                    ? new DocumentDTO
                    {
                        DocumentId = post.Document.DocumentId,
                        Title = post.Document.Title ?? string.Empty,
                        Description = post.Document.Description ?? string.Empty,
                        FileType = post.Document.FileType ?? string.Empty,
                        FilePath = post.Document.FilePath ?? string.Empty,
                        Visibility = post.Document.Visibility ?? "Public",
                        DownloadCount = post.Document.DownloadCount ?? 0,
                        CreatedAt = post.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        UpdatedAt = post.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                        Status = post.Document.Status ?? "active",
                        IsDeleted = post.Document.IsDeleted ?? false,
                        UserFullName = post.Document.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.Document.User?.ProfilePicture ?? "/img/avatar_main.jpg"
                    }
                    : null,

                IsOwner = userId.HasValue && post.UserId == userId.Value,
                IsLikedByCurrentUser = userId.HasValue &&
                                       (post.Likes?.Any(l => l.UserId == userId.Value && l.Type == "post") ?? false)
            };

            _logger.LogInformation("Post retrieved successfully for id: {PostId}", postId);
            return Ok(new ResponseDTO<PostViewModel>
            {
                Result = postViewModel,
                Message = "Post retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving post with id: {PostId}", postId);
            return BadRequest(new ResponseDTO<PostViewModel>
            {
                Result = null,
                Message = "Error retrieving post",
                IsSuccess = false
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreatePost([FromForm] CreatePostDTO postDto, List<IFormFile> imageFiles)
    {
        try
        {
            if (postDto == null)
            {
                _logger.LogWarning("CreatePostDTO is null");
                return BadRequest(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Invalid data",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("=== CreatePost Request Start ===");
            _logger.LogInformation("Content: {Content}",
                postDto?.Content?.Length > 50 ? postDto?.Content?.Substring(0, 50) + "..." : postDto?.Content);
            _logger.LogInformation("AccessModifier: {AccessModifier}", postDto?.AccessModifier);
            _logger.LogInformation("GroupId: {GroupId}", postDto?.GroupId);
            _logger.LogInformation("Image files count: {Count}", imageFiles?.Count ?? 0);

            var userId = GetCurrentUserId();
            if (!userId.HasValue || userId.Value <= 0)
            {
                _logger.LogWarning("Unauthorized access - no valid user ID");
                return Unauthorized(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Authorized user ID: {UserId}", userId.Value);

            // Handle GroupId
            long? groupId = null;
            if (postDto.GroupId.HasValue && postDto.GroupId.Value > 0)
                try
                {
                    var group = await _groupService.GetGroupByIdService(postDto.GroupId.Value);
                    groupId = postDto.GroupId.Value;
                }
                catch (KeyNotFoundException)
                {
                    _logger.LogWarning("Group with ID {GroupId} does not exist", postDto.GroupId.Value);
                    return BadRequest(new ResponseDTO<PostViewModel>
                    {
                        Result = null,
                        Message = "Group does not exist",
                        IsSuccess = false
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error checking group: {Message}", ex.Message);
                    groupId = null;
                }

            var newPost = new Post
            {
                UserId = userId.Value,
                Content = postDto.Content,
                AccessModifier = postDto.AccessModifier ?? "Public",
                GroupId = groupId,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                Status = "active",
                LikeCount = 0
            };

            var createdPost = await _postService.CreatePostAsync(newPost);
            if (createdPost == null)
            {
                _logger.LogWarning("Post creation failed in service layer");
                return BadRequest(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Failed to create post",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Post created with ID: {PostId}", createdPost.PostId);

            // Handle images
            var postImages = new List<PostImage>();
            if (imageFiles != null && imageFiles.Any())
            {
                _logger.LogInformation("Processing {Count} image files", imageFiles.Count);

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };

                foreach (var image in imageFiles)
                    try
                    {
                        if (image == null || image.Length == 0)
                        {
                            _logger.LogInformation("Skipping empty image file");
                            continue;
                        }

                        var fileExtension = Path.GetExtension(image.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            _logger.LogInformation("Skipping file with invalid extension: {Extension}", fileExtension);
                            continue;
                        }

                        _logger.LogInformation("Processing image: {FileName}, Size: {Size}, Type: {ContentType}",
                            image.FileName, image.Length, image.ContentType);

                        var imageUrl = await _fileService.UploadImageAsync(image);
                        _logger.LogInformation("Image uploaded to: {ImageUrl}", imageUrl);

                        postImages.Add(new PostImage
                        {
                            PostId = createdPost.PostId,
                            ImageUrl = imageUrl,
                            IsPrimary = postImages.Count == 0,
                            ArrangeOrder = postImages.Count + 1
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing image {FileName}: {Message}", image?.FileName,
                            ex.Message);
                    }

                if (postImages.Any())
                    try
                    {
                        await _postImageService.AddPostImagesService(postImages);
                        _logger.LogInformation("Added {Count} images to post {PostId}", postImages.Count,
                            createdPost.PostId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error saving images to database: {Message}", ex.Message);
                    }
            }

            var postViewModel = new PostViewModel
            {
                PostId = createdPost.PostId,
                UserId = createdPost.UserId,
                UserFullName = createdPost.User?.FullName ?? "Người dùng",
                UserProfilePicture = createdPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = createdPost.GroupId,
                Content = createdPost.Content ?? string.Empty,
                ImageUrls = postImages.Select(pi => pi.ImageUrl).ToList(),
                AccessModifier = createdPost.AccessModifier ?? "Public",
                LikeCount = createdPost.LikeCount ?? 0,
                CreatedAt = createdPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = createdPost.UpdatedAt ?? DateTime.UtcNow.AddHours(7)
            };

            _logger.LogInformation("Post created successfully");
            _logger.LogInformation("=== CreatePost Request End ===");

            return Ok(new ResponseDTO<PostViewModel>
            {
                Result = postViewModel,
                Message = "Post created successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ERROR in CreatePost: {Message}", ex.Message);
            _logger.LogInformation("=== CreatePost Request End with Error ===");

            return BadRequest(new ResponseDTO<PostViewModel>
            {
                Result = null,
                Message = "Server error occurred",
                IsSuccess = false
            });
        }
    }

    [HttpPut("edit")]
    public async Task<IActionResult> EditPost([FromBody] EditPostDTO model)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated for edit post");
                return Unauthorized(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }

            var post = await _postService.GetPostByIdAsync(model.PostId);
            if (post == null)
            {
                _logger.LogWarning("Post not found for edit: {PostId}", model.PostId);
                return NotFound(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });
            }

            if (post.UserId != userId.Value)
            {
                _logger.LogWarning("User {UserId} does not have permission to edit post {PostId}", userId.Value,
                    model.PostId);
                return StatusCode(403, new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "You do not have permission to edit this post",
                    IsSuccess = false
                });
            }

            if (model.IsShare)
                post.CustomContent = model.Content;
            else
                post.Content = model.Content;

            post.AccessModifier = model.AccessModifier;
            post.UpdatedAt = DateTime.UtcNow;

            var updatedPost = await _postService.UpdatePostAsync(post);

            var postViewModel = new PostViewModel
            {
                PostId = updatedPost.PostId,
                UserId = updatedPost.UserId,
                UserFullName = updatedPost.User?.FullName ?? "Người dùng",
                UserProfilePicture = updatedPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = updatedPost.GroupId,
                Content = updatedPost.Content ?? string.Empty,
                CustomContent = updatedPost.CustomContent ?? string.Empty,
                MediaUrl = updatedPost.MediaUrl ?? string.Empty,
                AccessModifier = updatedPost.AccessModifier ?? "Public",
                LikeCount = updatedPost.LikeCount ?? 0,
                SharedPostId = updatedPost.SharedPostId,
                CreatedAt = updatedPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = updatedPost.UpdatedAt ?? DateTime.UtcNow.AddHours(7)
            };

            _logger.LogInformation("Post updated successfully: {PostId}", model.PostId);
            return Ok(new ResponseDTO<PostViewModel>
            {
                Result = postViewModel,
                Message = "Post updated successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating post: {PostId}", model?.PostId);
            return BadRequest(new ResponseDTO<PostViewModel>
            {
                Result = null,
                Message = "Error updating post",
                IsSuccess = false
            });
        }
    }

    [HttpDelete("{postId}")]
    public async Task<IActionResult> DeletePost(long postId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated for delete post");
                return Unauthorized(new ResponseDTO<object>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }

            var post = await _postService.GetPostByIdAsync(postId);
            if (post == null)
            {
                _logger.LogWarning("Post not found for delete: {PostId}", postId);
                return NotFound(new ResponseDTO<object>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });
            }

            if (post.UserId != userId.Value)
            {
                _logger.LogWarning("User {UserId} does not have permission to delete post {PostId}", userId.Value,
                    postId);
                return StatusCode(403, new ResponseDTO<object>
                {
                    Result = null,
                    Message = "You do not have permission to delete this post",
                    IsSuccess = false
                });
            }

            var result = await _postService.DeletePostAsync(postId, userId.Value);
            if (!result)
            {
                _logger.LogWarning("Failed to delete post: {PostId}", postId);
                return BadRequest(new ResponseDTO<object>
                {
                    Result = null,
                    Message = "Failed to delete post",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Post deleted successfully: {PostId}", postId);
            return Ok(new ResponseDTO<object>
            {
                Result = null,
                Message = "Post deleted successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting post: {PostId}", postId);
            return BadRequest(new ResponseDTO<object>
            {
                Result = null,
                Message = "Error deleting post",
                IsSuccess = false
            });
        }
    }

    [HttpPost("like/{postId}")]
    public async Task<IActionResult> LikePost(long postId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated for like post");
                return Unauthorized(new ResponseDTO<LikePostResponse>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }

            // Get post to check owner
            var post = await _postService.GetPostByIdAsync(postId);
            if (post == null)
                return NotFound(new ResponseDTO<LikePostResponse>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });

            // Toggle like
            await _postService.ToggleLikePostAsync(userId.Value, postId);

            // Get current user info for notification
            var currentUser = await _userService.GetUserByIdService(userId.Value);
            var updatedPost = await _postService.GetPostByIdAsync(postId);


            if (post.UserId != userId.Value && updatedPost?.LikeCount > (post.LikeCount ?? 0))
                try
                {
                    var notification = new Notification
                    {
                        UserId = post.UserId,
                        Message = $"{currentUser?.FullName ?? "Someone"} liked your post",
                        Type = "like",
                        ReferenceId = postId,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow.AddHours(7),
                        UpdatedAt = DateTime.UtcNow.AddHours(7),
                        IsDeleted = false
                    };

                    // Check for recent similar notification to prevent spam
                    var hasRecentLike = await _notificationRepository.HasRecentSimilarNotificationAsync(
                        (int)post.UserId, "like", postId, TimeSpan.FromMinutes(5));

                    if (!hasRecentLike)
                    {
                        await _notificationRepository.AddNotificationAsync(notification);
                        _logger.LogInformation("Like notification created for user {UserId} by {ActorUserId}",
                            post.UserId, userId.Value);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating like notification");
                    // Don't fail the main operation if notification fails
                }

            var likeResponse = new LikePostResponse
            {
                LikeCount = updatedPost?.LikeCount ?? 0
            };

            _logger.LogInformation("Like toggled successfully for post: {PostId}", postId);
            return Ok(new ResponseDTO<LikePostResponse>
            {
                Result = likeResponse,
                Message = "Like toggled successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error liking post: {PostId}", postId);
            return BadRequest(new ResponseDTO<LikePostResponse>
            {
                Result = null,
                Message = "Error liking post",
                IsSuccess = false
            });
        }
    }

    [HttpPost("share")]
    public async Task<IActionResult> SharePost([FromBody] SharePostInputDTO model)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated for share post");
                return Unauthorized(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }


            var originalPost = await _postService.GetOriginalPostAsync(model.OriginalPostId);
            if (originalPost == null)
            {
                _logger.LogWarning("Original post not found for share: {OriginalPostId}", model.OriginalPostId);
                return NotFound(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Original post not found",
                    IsSuccess = false
                });
            }


            var sharedPost = new Post
            {
                UserId = userId.Value,
                Content = originalPost.Content,
                CustomContent = model.CustomContent,
                SharedPostId = originalPost.PostId,
                GroupId = originalPost.GroupId,
                CreatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                UpdatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                AccessModifier = model.AccessModifier ?? originalPost.AccessModifier,
                MediaUrl = originalPost.MediaUrl,
                Status = "active",
                LikeCount = 0
            };

            var result = await _postService.CreatePostAsync(sharedPost);

            if (result != null)
            {
                // Send notification to ORIGINAL post owner (not intermediate sharer)
                if (originalPost.UserId != userId.Value)
                    try
                    {
                        var currentUser = await _userService.GetUserByIdService(userId.Value);

                        var notification = new Notification
                        {
                            UserId = originalPost.UserId, // Notify ORIGINAL owner
                            Message = $"{currentUser?.FullName ?? "Someone"} shared your post",
                            Type = "share",
                            ReferenceId = result.PostId,
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                            UpdatedAt = DateTime.UtcNow.AddHours(7),
                            IsDeleted = false
                        };

                        await _notificationRepository.AddNotificationAsync(notification);
                        _logger.LogInformation("Share notification created for user {UserId} by {ActorUserId}",
                            originalPost.UserId, userId.Value);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error creating share notification");
                    }

                var postViewModel = new PostViewModel
                {
                    PostId = result.PostId,
                    UserId = result.UserId,
                    UserFullName = result.User?.FullName ?? "Người dùng",
                    UserProfilePicture = result.User?.ProfilePicture ?? "/img/avatar.jpg",
                    Content = result.Content ?? string.Empty,
                    CustomContent = result.CustomContent ?? string.Empty,
                    GroupId = result.GroupId,
                    MediaUrl = result.MediaUrl ?? string.Empty,
                    AccessModifier = result.AccessModifier ?? "Public",
                    LikeCount = result.LikeCount ?? 0,
                    SharedPostId = result.SharedPostId,
                    CreatedAt = result.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                    UpdatedAt = result.UpdatedAt ?? DateTime.UtcNow.AddHours(7),

                    // 🔥 CRITICAL FIX: Show ORIGINAL post information in the response
                    OriginalPost = new SharedPostInfo
                    {
                        PostId = originalPost.PostId,
                        UserId = originalPost.UserId,
                        UserFullName = originalPost.User?.FullName ?? "Người dùng", // ORIGINAL user name
                        UserProfilePicture =
                            originalPost.User?.ProfilePicture ?? "/img/avatar.jpg", // ORIGINAL user avatar
                        Content = originalPost.Content ?? string.Empty,
                        MediaUrl = originalPost.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                                   originalPost.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                        ImageUrls = originalPost.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                        CreatedAt = originalPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),

                        // Include Event and Document from original post if they exist
                        Event = originalPost.Event != null && !originalPost.Event.IsDelete
                            ? new EventDTO
                            {
                                EventId = originalPost.Event.EventId,
                                Name = originalPost.Event.Name ?? string.Empty,
                                Description = originalPost.Event.Description ?? string.Empty,
                                Type = originalPost.Event.Type ?? string.Empty,
                                MediaUrl = originalPost.Event.MediaUrl ?? string.Empty,
                                StartDate = originalPost.Event.StartDate,
                                EndDate = originalPost.Event.EndDate,
                                Location = originalPost.Event.Location ?? string.Empty,
                                CreateAt = originalPost.Event.CreateAt ?? DateTime.UtcNow,
                                UpdateAt = originalPost.Event.UpdateAt ?? DateTime.UtcNow,
                                Status = originalPost.Event.Status ?? "active",
                                IsDelete = originalPost.Event.IsDelete,
                                IsActive = originalPost.Event.IsActive,
                                CreatorFullName = originalPost.Event.User?.FullName ??
                                                  originalPost.Event.CreateByAdmin?.FullName ?? string.Empty,
                                CreatorProfilePicture = originalPost.Event.User?.ProfilePicture ??
                                                        originalPost.Event.CreateByAdmin?.ProfilePicture ??
                                                        "/img/avatar.jpg"
                            }
                            : null,

                        Document = originalPost.Document != null && originalPost.Document.IsDeleted == false
                            ? new DocumentDTO
                            {
                                DocumentId = originalPost.Document.DocumentId,
                                Title = originalPost.Document.Title ?? string.Empty,
                                Description = originalPost.Document.Description ?? string.Empty,
                                FileType = originalPost.Document.FileType ?? string.Empty,
                                FilePath = originalPost.Document.FilePath ?? string.Empty,
                                Visibility = originalPost.Document.Visibility ?? "Public",
                                DownloadCount = originalPost.Document.DownloadCount ?? 0,
                                CreatedAt = originalPost.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                                UpdatedAt = originalPost.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                                Status = originalPost.Document.Status ?? "active",
                                IsDeleted = originalPost.Document.IsDeleted ?? false,
                                UserFullName = originalPost.Document.User?.FullName ?? "Người dùng",
                                UserProfilePicture = originalPost.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null
                    }
                };

                _logger.LogInformation("Post shared successfully: {PostId}", result.PostId);
                return Ok(new ResponseDTO<PostViewModel>
                {
                    Result = postViewModel,
                    Message = "Post shared successfully",
                    IsSuccess = true
                });
            }

            _logger.LogWarning("Failed to share post: {OriginalPostId}", model.OriginalPostId);
            return BadRequest(new ResponseDTO<PostViewModel>
            {
                Result = null,
                Message = "Failed to share post",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sharing post: {OriginalPostId}", model?.OriginalPostId);
            return BadRequest(new ResponseDTO<PostViewModel>
            {
                Result = null,
                Message = "Error sharing post",
                IsSuccess = false
            });
        }
    }

    [HttpPost("share_event/{eventId}")]
    public async Task<IActionResult> ShareEvent(int eventId)
    {
        try
        {
            if (eventId == null)
            {
                _logger.LogWarning("Event is null");
                return BadRequest(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Invalid data",
                    IsSuccess = false
                });
            }

            var eventDetails = await _eventService.GetEventByIdService(eventId);
            if (eventDetails == null)
            {
                _logger.LogWarning("Event not found with ID: {EventId}", eventId);
                return BadRequest(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Event not found!",
                    IsSuccess = false
                });
            }

            var userId = GetCurrentUserId();
            if (!userId.HasValue || userId.Value <= 0)
            {
                _logger.LogWarning("Unauthorized access - no valid user ID");
                return Unauthorized(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Authorized user ID: {UserId}", userId.Value);

            var newPost = new Post
            {
                UserId = userId.Value,
                AccessModifier = "Public",
                Content = $"Shared event {eventDetails.Name}!",
                EventId = eventId,
                GroupId = null,
                CreatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                Status = "active",
                LikeCount = 0
            };

            var createdPost = await _postService.CreatePostAsync(newPost);
            if (createdPost == null)
            {
                _logger.LogWarning("Post creation failed in service layer");
                return BadRequest(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Failed to create post",
                    IsSuccess = false
                });
            }

            return Ok(new ResponseDTO<string>
            {
                Result = "Post created successfully",
                Message = "Post created successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Server error occurred",
                IsSuccess = false
            });
        }
    }

    [HttpPost("share_document/{documentId}")]
    public async Task<IActionResult> ShareDocument(Guid documentId)
    {
        try
        {
            if (documentId == null)
            {
                _logger.LogWarning("DocumentID is null");
                return BadRequest(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Invalid data",
                    IsSuccess = false
                });
            }

            var documentDetails = await _documentService.GetDocumentByIdService(documentId);
            if (documentDetails == null)
            {
                _logger.LogWarning("Document not found with ID: {DocumentId}", documentId);
                return BadRequest(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Document not found!",
                    IsSuccess = false
                });
            }

            var userId = GetCurrentUserId();
            if (!userId.HasValue || userId.Value <= 0)
            {
                _logger.LogWarning("Unauthorized access - no valid user ID");
                return Unauthorized(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Authorized user ID: {UserId}", userId.Value);

            var newPost = new Post
            {
                UserId = userId.Value,
                AccessModifier = "Public",
                Content = $"Shared Document {documentDetails.Title}!",
                DocumentId = documentId,
                GroupId = null,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                Status = "active",
                LikeCount = 0
            };

            var createdPost = await _postService.CreatePostAsync(newPost);
            if (createdPost == null)
            {
                _logger.LogWarning("Post creation failed in service layer");
                return BadRequest(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Failed to create post",
                    IsSuccess = false
                });
            }

            return Ok(new ResponseDTO<string>
            {
                Result = "Post created successfully",
                Message = "Post created successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Server error occurred",
                IsSuccess = false
            });
        }
    }

    [HttpGet("likers/{postId}")]
    public async Task<IActionResult> GetUsersWhoLikedPost(long postId)
    {
        try
        {
            var post = await _postService.GetPostByIdAsync(postId);
            if (post == null)
            {
                _logger.LogWarning("Post not found for get likers: {PostId}", postId);
                return NotFound(new ResponseDTO<List<UserBasicInfo>>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });
            }

            var users = await _postService.GetUsersWhoLikedPostAsync(postId);

            var userViewModels = users.Select(u => new UserBasicInfo
            {
                UserId = u.UserId,
                FullName = u.FullName ?? string.Empty,
                ProfilePicture = u.ProfilePicture ?? "/img/avatar.jpg",
                Email = u.Email ?? string.Empty
            }).ToList();

            _logger.LogInformation("Users who liked post retrieved successfully: {PostId}", postId);
            return Ok(new ResponseDTO<List<UserBasicInfo>>
            {
                Result = userViewModels,
                Message = "Users retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving users who liked post: {PostId}", postId);
            return BadRequest(new ResponseDTO<List<UserBasicInfo>>
            {
                Result = null,
                Message = "Error retrieving users who liked post",
                IsSuccess = false
            });
        }
    }

    [HttpGet("group/{groupId}")]
    public async Task<IActionResult> GetPostsByGroup(long groupId, int page = 1, int limit = 10)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated for get group posts");
                return Unauthorized(new ResponseDTO<List<PostViewModel>>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }

            // Get group details to check privacy level
            var group = await _groupService.GetGroupByIdService(groupId);
            if (group == null)
            {
                _logger.LogWarning("Group not found: {GroupId}", groupId);
                return NotFound(new ResponseDTO<List<PostViewModel>>
                {
                    Result = null,
                    Message = "Group not found",
                    IsSuccess = false
                });
            }

            // Check if user is a member of the group using service
            var userMembership = await _groupMemberService.GetGroupMemberByUserAndGroupAsync(userId.Value, groupId);
            var isMember = userMembership != null && userMembership.IsActive.Value;

            // Check permissions based on privacy level
            if (group.PrivacyLevel?.ToLower() == "private" && !isMember)
            {
                _logger.LogWarning("User {UserId} attempted to access private group {GroupId} without membership",
                    userId.Value, groupId);
                return StatusCode(403, new ResponseDTO<List<PostViewModel>>
                {
                    Result = null,
                    Message = "You must be a member to view posts in this private group",
                    IsSuccess = false
                });
            }

            // Get posts for the group
            var posts = await _postService.GetPostsByGroupIdAsync(groupId, page, limit);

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
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                IsLikedByCurrentUser = userId.HasValue &&
                                       (post.Likes?.Any(l => l.UserId == userId && l.Type == "post") ?? false),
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
                        CreatedAt = post.SharedPost.CreatedAt ?? DateTime.UtcNow.AddHours(7)
                    }
                    : null,

                Comments = post.Comments?.Select(c => new CommentBasicInfo
                {
                    CommentId = c.CommentId,
                    Content = c.Content ?? string.Empty,
                    UserId = c.UserId,
                    UserFullName = c.User?.FullName ?? "Người dùng",
                    UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar.jpg",
                    CreatedAt = c.CreatedAt ?? DateTime.UtcNow.AddHours(7)
                }).ToList() ?? new List<CommentBasicInfo>()
            }).ToList() ?? new List<PostViewModel>();

            _logger.LogInformation(
                "Group posts retrieved successfully: {GroupId}, Count: {Count}, User: {UserId}, IsMember: {IsMember}",
                groupId, postViewModels.Count, userId.Value, isMember);

            return Ok(new ResponseDTO<List<PostViewModel>>
            {
                Result = postViewModels,
                Message = "Group posts retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving group posts: {GroupId}", groupId);
            return BadRequest(new ResponseDTO<List<PostViewModel>>
            {
                Result = null,
                Message = "Error retrieving group posts",
                IsSuccess = false
            });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchPosts(
        [FromQuery] string? keyword,
        [FromQuery] long? userId,
        [FromQuery] long? groupId,
        [FromQuery] int? minLikeCount,
        [FromQuery] string? accessModifier,
        [FromQuery] string? status,
        [FromQuery] bool? isDeleted = false
    )
    {
        _logger.LogInformation("Đang tìm kiếm bài viết với các điều kiện...");

        try
        {
            var currentUserId = GetCurrentUserId();

            var matchedPosts = await _postService.SearchPostsByContentAsync(
                keyword,
                userId,
                groupId,
                minLikeCount,
                accessModifier,
                status,
                isDeleted
            );

            _logger.LogInformation("Tìm thấy {Count} bài viết phù hợp", matchedPosts.Count);

            var posts = await _postService.GetPostsWithAccessControlService(userId);

            var postViewModels = matchedPosts?.Select(post => new PostViewModel
            {
                PostId = post.PostId,
                UserId = post.UserId,
                UserFullName = post.User?.FullName ?? "Người dùng",
                UserProfilePicture = post.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = post.GroupId,
                Content = post.Content ?? string.Empty,
                CustomContent = post.CustomContent ?? string.Empty,
                MediaUrl = post.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                           post.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                ImageUrls = post.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                AccessModifier = post.AccessModifier ?? "Public",
                LikeCount = post.LikeCount ?? 0,
                CommentCount = post.Comments?.Count(c => c.IsDeleted != true) ?? 0,
                ShareCount = post.InverseSharedPost?.Count ?? 0,
                SharedPostId = post.SharedPostId,
                CreatedAt = post.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                UpdatedAt = post.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = post.UserId == userId,
                IsLikedByCurrentUser = userId.HasValue && (post.Likes?.Any(l => l.UserId == userId) ?? false),

                OriginalPost = post.SharedPost != null
                    ? new SharedPostInfo
                    {
                        PostId = post.SharedPost.PostId,
                        UserId = post.SharedPost.UserId,
                        UserFullName = post.SharedPost.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.SharedPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                        Content = post.SharedPost.Content ?? string.Empty,
                        MediaUrl = post.SharedPost.PostImages?.FirstOrDefault(pi => pi.IsPrimary == true)?.ImageUrl ??
                                   post.SharedPost.PostImages?.FirstOrDefault()?.ImageUrl ?? string.Empty,
                        ImageUrls =
                            post.SharedPost.PostImages?.Select(pi => pi.ImageUrl).ToList() ?? new List<string>(),
                        CreatedAt = post.SharedPost.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        Event = post.SharedPost.Event != null
                            ? new EventDTO
                            {
                                EventId = post.SharedPost.Event.EventId,
                                Name = post.SharedPost.Event.Name ?? string.Empty,
                                Description = post.SharedPost.Event.Description ?? string.Empty,
                                Type = post.SharedPost.Event.Type ?? string.Empty,
                                MediaUrl = post.SharedPost.Event.MediaUrl ?? string.Empty,
                                StartDate = post.SharedPost.Event.StartDate,
                                EndDate = post.SharedPost.Event.EndDate,
                                Location = post.SharedPost.Event.Location ?? string.Empty,
                                CreateAt = post.SharedPost.Event.CreateAt ?? DateTime.UtcNow,
                                UpdateAt = post.SharedPost.Event.UpdateAt ?? DateTime.UtcNow,
                                Status = post.SharedPost.Event.Status ?? "active",
                                IsDelete = post.SharedPost.Event.IsDelete,
                                IsActive = post.SharedPost.Event.IsActive,
                                CreatorFullName = post.SharedPost.Event.User?.FullName ?? "Người dùng",
                                CreatorProfilePicture = post.SharedPost.Event.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null,
                        Document = post.SharedPost.Document != null
                            ? new DocumentDTO
                            {
                                DocumentId = post.SharedPost.Document.DocumentId,
                                Title = post.SharedPost.Document.Title ?? string.Empty,
                                Description = post.SharedPost.Document.Description ?? string.Empty,
                                FilePath = post.SharedPost.Document.FilePath ?? string.Empty,
                                CreatedAt = post.SharedPost.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                                UpdatedAt = post.SharedPost.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                                Status = post.SharedPost.Document.Status ?? "active",
                                UserFullName = post.SharedPost.Document.User?.FullName ?? "Người dùng",
                                UserProfilePicture = post.SharedPost.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                            }
                            : null
                    }
                    : null,

                Comments = post.Comments?.Select(c => new CommentBasicInfo
                {
                    CommentId = c.CommentId,
                    Content = c.Content ?? string.Empty,
                    UserId = c.UserId,
                    UserFullName = c.User?.FullName ?? "Người dùng",
                    UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar.jpg",
                    CreatedAt = c.CreatedAt ?? DateTime.UtcNow.AddHours(7)
                }).ToList() ?? new List<CommentBasicInfo>(),

                Event = post.Event != null
                    ? new EventDTO
                    {
                        EventId = post.Event.EventId,
                        Name = post.Event.Name ?? string.Empty,
                        Description = post.Event.Description ?? string.Empty,
                        Type = post.Event.Type ?? string.Empty,
                        MediaUrl = post.Event.MediaUrl ?? string.Empty,
                        StartDate = post.Event.StartDate,
                        EndDate = post.Event.EndDate,
                        Location = post.Event.Location ?? string.Empty,
                        CreateAt = post.Event.CreateAt ?? DateTime.UtcNow,
                        UpdateAt = post.Event.UpdateAt ?? DateTime.UtcNow,
                        Status = post.Event.Status ?? "active",
                        IsDelete = post.Event.IsDelete,
                        IsActive = post.Event.IsActive,
                        CreatorFullName = post.Event.User?.FullName ?? "Người dùng",
                        CreatorProfilePicture = post.Event.User?.ProfilePicture ?? "/img/avatar.jpg"
                    }
                    : null,

                Document = post.Document != null
                    ? new DocumentDTO
                    {
                        DocumentId = post.Document.DocumentId,
                        Title = post.Document.Title,
                        Description = post.Document.Description ?? string.Empty,
                        FileType = post.Document.FileType ?? string.Empty,
                        FilePath = post.Document.FilePath,
                        Visibility = post.Document.Visibility ?? "Public",
                        DownloadCount = post.Document.DownloadCount ?? 0,
                        CreatedAt = post.Document.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                        UpdatedAt = post.Document.UpdatedAt ?? DateTime.UtcNow.AddHours(7),
                        Status = post.Document.Status ?? "active",
                        IsDeleted = post.Document.IsDeleted ?? false,
                        UserFullName = post.Document.User?.FullName ?? "Người dùng",
                        UserProfilePicture = post.Document.User?.ProfilePicture ?? "/img/avatar.jpg"
                    }
                    : null
            }).ToList() ?? new List<PostViewModel>();

            return Ok(new ResponseDTO<List<PostViewModel>>
            {
                IsSuccess = true,
                Message = "Tìm kiếm thành công.",
                Result = postViewModels
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm bài viết.");
            return StatusCode(500, new ResponseDTO<List<PostViewModel>>
            {
                IsSuccess = false,
                Message = "Đã xảy ra lỗi khi tìm kiếm bài viết.",
                Result = null
            });
        }
    }


    [HttpPut("delete_status")]
    public async Task<IActionResult> UpdateIsDeleted([FromQuery] long postId, [FromQuery] bool isDeleted)
    {
        try
        {
            if (postId <= 0)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Invalid User ID.",
                    Result = null
                });

            var post = await _postService.GetPostByIdAsync(postId);
            if (post == null)
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = $"Post with ID {postId} not found.",
                    Result = null
                });

            post.IsDeleted = isDeleted;
            post.UpdatedAt = DateTime.UtcNow;

            var result = await _postService.UpdatePostAsync(post);
            if (result == null)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Failed to update user status.",
                    Result = null
                });

            _logger.LogInformation("Post ID {postId} status updated: IsDeleted = {IsDeleted}", postId, isDeleted);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = $"User ID {postId} has been updated. IsDeleted = {isDeleted}",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating IsDeleted for post ID {UserId}", postId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "An unexpected error occurred.",
                Result = null
            });
        }
    }

    [HttpPut("admin/edit")]
    public async Task<IActionResult> EditPostAsAdmin([FromBody] EditAdminPostDTO model)
    {
        try
        {
            var adminId = GetCurrentUserId();
            if (!adminId.HasValue)
            {
                _logger.LogWarning("Admin not authenticated for editing post");
                return Unauthorized(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Admin not authenticated",
                    IsSuccess = false
                });
            }

            var post = await _postService.GetPostByIdAsync(model.PostId);
            if (post == null)
            {
                _logger.LogWarning("Post not found for admin edit: {PostId}", model.PostId);
                return NotFound(new ResponseDTO<PostViewModel>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });
            }

            // Chỉ cập nhật nếu dữ liệu khác hoặc được nhập mới
            if (!string.IsNullOrWhiteSpace(model.Content))
            {
                if (model.IsShare)
                {
                    if (post.CustomContent != model.Content)
                        post.CustomContent = model.Content;
                }
                else
                {
                    if (post.Content != model.Content)
                        post.Content = model.Content;
                }
            }

            if (!string.IsNullOrWhiteSpace(model.AccessModifier) && post.AccessModifier != model.AccessModifier)
                post.AccessModifier = model.AccessModifier;

            // ADD THIS: Update Status if provided
            if (!string.IsNullOrWhiteSpace(model.Status) && post.Status != model.Status) post.Status = model.Status;

            // Gán thông tin cập nhật bởi Admin
            post.UpdatedAt = DateTime.UtcNow;
            post.UpdatedBy = adminId;
            post.IsDeleted = true; // Ẩn bài viết sau khi admin chỉnh sửa

            var updatedPost = await _postService.UpdatePostAsync(post);

            var postViewModel = new PostViewModel
            {
                PostId = updatedPost.PostId,
                UserId = updatedPost.UserId,
                UserFullName = updatedPost.User?.FullName ?? "Người dùng",
                UserProfilePicture = updatedPost.User?.ProfilePicture ?? "/img/avatar.jpg",
                GroupId = updatedPost.GroupId,
                Content = updatedPost.Content ?? string.Empty,
                CustomContent = updatedPost.CustomContent ?? string.Empty,
                MediaUrl = updatedPost.MediaUrl ?? string.Empty,
                AccessModifier = updatedPost.AccessModifier ?? "Public",
                LikeCount = updatedPost.LikeCount ?? 0,
                SharedPostId = updatedPost.SharedPostId,
                CreatedAt = updatedPost.CreatedAt ?? DateTime.UtcNow,
                UpdatedAt = updatedPost.UpdatedAt ?? DateTime.UtcNow,
                Status = updatedPost.Status ?? string.Empty // ADD THIS if PostViewModel has Status property
            };

            _logger.LogInformation("Post updated successfully by admin: {PostId}", model.PostId);
            return Ok(new ResponseDTO<PostViewModel>
            {
                Result = postViewModel,
                Message = "Post updated successfully by admin",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating post by admin: {PostId}", model?.PostId);
            return BadRequest(new ResponseDTO<PostViewModel>
            {
                Result = null,
                Message = "Error updating post by admin",
                IsSuccess = false
            });
        }
    }

    [HttpPut("admin/{postId}")]
    public async Task<IActionResult> AdminUpdatePostStatus(long postId, [FromBody] EditAdminPostDTO dto)
    {
        try
        {
            _logger.LogInformation("Received request to update post {PostId} with IsDeleted: {IsDeleted}", postId,
                dto.IsDeleted);

            var adminId = GetCurrentUserId();
            if (!adminId.HasValue)
            {
                _logger.LogWarning("Admin not authenticated for post update {PostId}", postId);
                return Unauthorized(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Admin not authenticated"
                });
            }

            var post = new Post
            {
                PostId = dto.PostId,
                IsDeleted = dto.IsDeleted,
            };

            var result = await _postService.UpdatePostAsAdminAsync(post, (long)adminId);
            if (result == null)
            {
                _logger.LogWarning("Post {PostId} not found", postId);
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Post not found"
                });
            }

            _logger.LogInformation("Successfully updated post {PostId}", postId);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = "Post status updated successfully",
                Result = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating post {PostId}", postId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }
}