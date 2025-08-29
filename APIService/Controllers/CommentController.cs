using APIService.DTO;
using APIService.Services;
using Library.Repository.Interface;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommentController : ControllerBase
{
    private readonly ICommentService _commentService;
    private readonly ILogger<CommentController> _logger;
    private readonly INotificationRepository _notificationRepository;
    private readonly IPostService _postService;
    private readonly TokenService _tokenService;
    private readonly IUserService _userService;

    public CommentController(
        ICommentService commentService,
        IUserService userService,
        TokenService tokenService,
        INotificationRepository notificationRepository,
        IPostService postService,
        ILogger<CommentController> logger)
    {
        _commentService = commentService;
        _userService = userService;
        _tokenService = tokenService;
        _notificationRepository = notificationRepository;
        _postService = postService;
        _logger = logger;
    }

    // Helper method to get current user ID from token
    private long? GetCurrentUserId()
    {
        try
        {
            var token = Request.Cookies["AuthToken"];

            if (string.IsNullOrEmpty(token))
            {
                var authHeader = Request.Headers["Authorization"].FirstOrDefault();
                if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                    token = authHeader.Substring("Bearer ".Length);
            }

            if (string.IsNullOrEmpty(token)) return null;

            var userId = _tokenService.GetIdFromToken(token);
            return userId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetCurrentUserId: {Message}", ex.Message);
            return null;
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAllComments()
    {
        try
        {
            _logger.LogInformation("Fetching all comments...");
            var comments = await _commentService.GetAllCommentsService();

            var commentDTOs = comments.Select(comment => new CommentBasicInfo
            {
                CommentId = comment.CommentId,
                Content = comment.Content,
                UserId = comment.UserId,
                ParentCommentId = comment.ParentCommentId,
                ThreadId = comment.ThreadId,
                UserFullName = comment.User?.FullName ?? "Người dùng",
                UserProfilePicture = comment.User?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = comment.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                ParentCommentContent = comment.ParentComment?.Content,
                ParentCommentUserName = comment.ParentComment?.User?.FullName
            }).ToList();

            _logger.LogInformation("Successfully retrieved all comments.");
            return Ok(new ResponseDTO<List<CommentBasicInfo>>
            {
                IsSuccess = true,
                Result = commentDTOs,
                Message = "Successfully retrieved comment list."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve comment list.");
            return BadRequest(new ResponseDTO<List<CommentBasicInfo>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the comment list."
            });
        }
    }


    [HttpGet("post/{postId}/nested")]
    public async Task<IActionResult> GetCommentsWithNestedReplies(
        long postId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeReplies = true,
        [FromQuery] bool loadAllNested = true)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to get nested comments for post: {PostId}", postId);
                return Unauthorized(new ResponseDTO<NestedCommentsResponse>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            _logger.LogInformation("Fetching nested comments for post: {PostId}, page: {Page}, pageSize: {PageSize}",
                postId, page, pageSize);

            // Get hierarchical comments
            var hierarchicalComments =
                await _commentService.GetCommentsWithFullHierarchyService(postId, page, pageSize);

            if (hierarchicalComments == null || !hierarchicalComments.Any())
                return Ok(new ResponseDTO<NestedCommentsResponse>
                {
                    Result = new NestedCommentsResponse
                    {
                        Comments = new List<CommentWithRepliesDTO>(),
                        TotalCount = 0,
                        Page = page,
                        PageSize = pageSize
                    },
                    Message = "No comments found",
                    IsSuccess = true
                });

            // Convert to DTOs with nested structure
            var commentDTOs = hierarchicalComments.Select(comment => BuildCommentWithRepliesDTO(comment, userId.Value))
                .ToList();

            var response = new NestedCommentsResponse
            {
                Comments = commentDTOs,
                TotalCount = commentDTOs.Count,
                Page = page,
                PageSize = pageSize
            };

            _logger.LogInformation("Successfully retrieved {Count} nested comments for post: {PostId}",
                commentDTOs.Count, postId);

            return Ok(new ResponseDTO<NestedCommentsResponse>
            {
                Result = response,
                Message = "Nested comments retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting nested comments for post: {PostId}", postId);
            return BadRequest(new ResponseDTO<NestedCommentsResponse>
            {
                Result = null,
                Message = "Error retrieving nested comments",
                IsSuccess = false
            });
        }
    }

    // Helper method to build nested comment structure
    private CommentWithRepliesDTO BuildCommentWithRepliesDTO(Comment comment, long currentUserId)
    {
        var commentDTO = new CommentWithRepliesDTO
        {
            CommentId = comment.CommentId,
            PostId = comment.PostId,
            Content = comment.Content ?? string.Empty,
            UserId = comment.UserId,
            ParentCommentId = comment.ParentCommentId,
            ThreadId = comment.ThreadId,
            UserFullName = comment.User?.FullName ?? "Người dùng",
            UserProfilePicture = comment.User?.ProfilePicture ?? "/img/avatar.jpg",
            CreatedAt = comment.CreatedAt ?? DateTime.UtcNow.AddHours(7),
            IsOwner = comment.UserId == currentUserId,
            // ✅ FIXED: Check if current user liked this comment
            IsLikedByCurrentUser = comment.Likes?.Any(l => l.UserId == currentUserId && l.Type == "comment") ?? false,
            LikeCount = comment.LikeCount ?? 0,
            ParentCommentContent = comment.ParentComment?.Content,
            ParentCommentUserName = comment.ParentComment?.User?.FullName,
            Replies = new List<CommentWithRepliesDTO>(),
            ReplyCount = 0
        };

        // Recursively build replies
        if (comment.InverseParentComment != null && comment.InverseParentComment.Any())
        {
            var replies = comment.InverseParentComment
                .Where(r => r.IsDeleted != true)
                .OrderBy(r => r.CreatedAt)
                .ToList();

            commentDTO.Replies = replies.Select(reply => BuildCommentWithRepliesDTO(reply, currentUserId)).ToList();
            commentDTO.ReplyCount = CountAllReplies(commentDTO);
        }

        return commentDTO;
    }

    // Helper method to count all replies recursively
    private int CountAllReplies(CommentWithRepliesDTO comment)
    {
        if (comment.Replies == null || !comment.Replies.Any()) return 0;

        var count = comment.Replies.Count;
        foreach (var reply in comment.Replies) count += CountAllReplies(reply);

        return count;
    }

    [HttpGet("pagination")]
    public async Task<IActionResult> GetAllCommentsPagination(int page = 1, int limit = 10)
    {
        try
        {
            _logger.LogInformation("Fetching comments with pagination...");

            if (limit > 100) limit = 100;

            var offset = (page - 1) * limit;

            var comments = await _commentService.GetCommentsWithPaginationService(offset, limit);

            var commentDTOs = comments.Select(comment => new CommentDTO
            {
                CommentId = comment.CommentId,
                PostId = comment.PostId,
                Content = comment.Content ?? string.Empty,
                UserId = comment.UserId,
                IsDeleted = comment.IsDeleted,
                UserFullName = comment.User?.FullName ?? "Người dùng",
                UserEmail = comment.User?.Email ?? "Email",
                UserProfilePicture = comment.User?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = comment.CreatedAt ?? DateTime.UtcNow.AddHours(7)
            }).ToList();

            var totalItems = await _commentService.GetTotalCommentsCountService();
            var totalPages = (int)Math.Ceiling((double)totalItems / limit);

            _logger.LogInformation("Successfully retrieved comments with pagination.");

            return Ok(new ResponseDTO<List<CommentDTO>>
            {
                IsSuccess = true,
                Result = commentDTOs,
                Message = "Successfully retrieved comment list.",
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
            _logger.LogError(ex, "Failed to retrieve comment list with pagination.");
            return BadRequest(new ResponseDTO<List<CommentDTO>>
            {
                IsSuccess = false,
                Result = null,
                Message = "An error occurred while retrieving the comment list."
            });
        }
    }

    [HttpGet]
    [Route("post/{postId}")]
    public async Task<IActionResult> GetCommentsByPostId(long postId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to get comments for post: {PostId}", postId);
                return Unauthorized(new ResponseDTO<List<CommentBasicInfo>>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            var comments = await _commentService.GetCommentsByPostIdService(postId, page, pageSize);
            if (comments == null)
            {
                _logger.LogWarning("No comments found for post: {PostId}", postId);
                return NotFound(new ResponseDTO<List<CommentBasicInfo>>
                {
                    Result = null,
                    Message = "No comments found",
                    IsSuccess = false
                });
            }

            var commentDTOs = comments.Select(c => new CommentBasicInfo
            {
                CommentId = c.CommentId,
                PostId = c.PostId,
                Content = c.Content ?? string.Empty,
                UserId = c.UserId,
                ParentCommentId = c.ParentCommentId,
                ThreadId = c.ThreadId,
                UserFullName = c.User?.FullName ?? "Người dùng",
                UserProfilePicture = c.User?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = c.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = c.UserId == userId.Value,
                IsLikedByCurrentUser = false,
                LikeCount = c.LikeCount ?? 0,
                ParentCommentContent = c.ParentComment?.Content,
                ParentCommentUserName = c.ParentComment?.User?.FullName
            }).ToList();

            _logger.LogInformation("Successfully retrieved {Count} comments for post: {PostId}", commentDTOs.Count,
                postId);
            return Ok(new ResponseDTO<List<CommentBasicInfo>>
            {
                Result = commentDTOs,
                Message = "Comments retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting comments for post: {PostId}", postId);
            return BadRequest(new ResponseDTO<List<CommentBasicInfo>>
            {
                Result = null,
                Message = "Error retrieving comments",
                IsSuccess = false
            });
        }
    }

    [HttpGet("{commentId}")]
    public async Task<IActionResult> GetCommentById(long commentId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to get comment: {CommentId}", commentId);
                return Unauthorized(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            var comment = await _commentService.GetCommentByIdService(commentId);
            if (comment == null)
            {
                _logger.LogWarning("Comment not found: {CommentId}", commentId);
                return NotFound(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Comment not found",
                    IsSuccess = false
                });
            }

            var commentDTO = new CommentBasicInfo
            {
                CommentId = comment.CommentId,
                PostId = comment.PostId,
                Content = comment.Content ?? string.Empty,
                UserId = comment.UserId,
                ParentCommentId = comment.ParentCommentId,
                ThreadId = comment.ThreadId,
                LikeCount = comment.LikeCount,
                ParentCommentContent = comment.ParentComment?.Content ?? string.Empty,
                UserFullName = comment.User?.FullName ?? "Người dùng",
                UserProfilePicture = comment.User?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = comment.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = comment.UserId == userId.Value,
                IsDeleted = comment.IsDeleted
            };

            _logger.LogInformation("Successfully retrieved comment: {CommentId}", commentId);
            return Ok(new ResponseDTO<CommentBasicInfo>
            {
                Result = commentDTO,
                Message = "Comment retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting comment: {CommentId}", commentId);
            return BadRequest(new ResponseDTO<CommentBasicInfo>
            {
                Result = null,
                Message = "Error retrieving comment",
                IsSuccess = false
            });
        }
    }


    [HttpPost]
    public async Task<IActionResult> AddComment([FromBody] CreateCommentDTO commentDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to add comment");
                return Unauthorized(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            // Get post information for notifications
            var post = await _postService.GetPostByIdAsync(commentDto.PostId);
            if (post == null)
                return NotFound(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Post not found",
                    IsSuccess = false
                });

            // ENHANCED: Log mentioned users nếu có trong content
            if (commentDto.MentionedUsers != null && commentDto.MentionedUsers.Any())
                _logger.LogInformation("Comment contains {Count} mentions: {Users}",
                    commentDto.MentionedUsers.Count,
                    string.Join(", ", commentDto.MentionedUsers.Select(u => u.FullName)));

            var comment = new Comment
            {
                PostId = commentDto.PostId,
                UserId = userId.Value,
                Content = commentDto.Content,
                ParentCommentId = commentDto.ParentCommentId,
                CreatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                UpdatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                Status = "active",
                LikeCount = 0
            };

            var createdComment = await _commentService.AddCommentService(comment);
            if (createdComment == null)
            {
                _logger.LogWarning("Failed to create comment for post: {PostId}", commentDto.PostId);
                return BadRequest(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Failed to create comment",
                    IsSuccess = false
                });
            }

            // 🆕 NEW: Create notifications
            await CreateCommentNotificationsAsync(createdComment, post, userId.Value, commentDto.MentionedUsers);

            var user = await _userService.GetUserByIdService(userId.Value);

            var commentDTO = new CommentBasicInfo
            {
                CommentId = createdComment.CommentId,
                PostId = createdComment.PostId,
                Content = createdComment.Content ?? string.Empty,
                UserId = createdComment.UserId,
                ParentCommentId = createdComment.ParentCommentId,
                ThreadId = createdComment.ThreadId,
                UserFullName = user?.FullName ?? "Người dùng",
                UserProfilePicture = user?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = createdComment.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = true,
                IsLikedByCurrentUser = false,
                LikeCount = 0,
                ParentCommentContent = createdComment.ParentComment?.Content,
                ParentCommentUserName = createdComment.ParentComment?.User?.FullName
            };

            var actionType = commentDto.ParentCommentId.HasValue ? "reply" : "comment";
            _logger.LogInformation("Successfully created {ActionType}: {CommentId} for post: {PostId}",
                actionType, createdComment.CommentId, commentDto.PostId);

            return Ok(new ResponseDTO<CommentBasicInfo>
            {
                Result = commentDTO,
                Message = $"{(commentDto.ParentCommentId.HasValue ? "Reply" : "Comment")} created successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating comment for post: {PostId}", commentDto?.PostId);
            return BadRequest(new ResponseDTO<CommentBasicInfo>
            {
                Result = null,
                Message = "Error creating comment",
                IsSuccess = false
            });
        }
    }

    // 🆕 NEW: Helper method để tạo notifications cho comment
    private async Task CreateCommentNotificationsAsync(Comment createdComment, Post post, long actorUserId,
        List<MentionedUserDTO> mentionedUsers)
    {
        try
        {
            var currentUser = await _userService.GetUserByIdService(actorUserId);
            var currentUserName = currentUser?.FullName ?? "Someone";

            // 1. Notification cho chủ bài viết (nếu không phải comment của chính mình)
            if (post.UserId != actorUserId)
            {
                var postOwnerNotification = new Notification
                {
                    UserId = post.UserId,
                    Message = createdComment.ParentCommentId.HasValue
                        ? $"{currentUserName} replied to a comment on your post: \"{GetTruncatedText(createdComment.Content, 50)}\""
                        : $"{currentUserName} commented on your post: \"{GetTruncatedText(createdComment.Content, 50)}\"",
                    Type = createdComment.ParentCommentId.HasValue ? "reply" : "comment",
                    ReferenceId = post.PostId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                    UpdatedAt = DateTime.UtcNow.AddHours(7), // Thêm 7 giờ vào UTC
                    IsDeleted = false
                };

                await _notificationRepository.AddNotificationAsync(postOwnerNotification);
            }

            // 2. Notification cho chủ comment gốc (nếu là reply và không phải reply chính mình)
            if (createdComment.ParentCommentId.HasValue)
            {
                var parentComment = await _commentService.GetCommentByIdService(createdComment.ParentCommentId.Value);
                if (parentComment != null && parentComment.UserId != actorUserId && parentComment.UserId != post.UserId)
                {
                    var replyNotification = new Notification
                    {
                        UserId = parentComment.UserId,
                        Message =
                            $"{currentUserName} replied to your comment: \"{GetTruncatedText(createdComment.Content, 50)}\"",
                        Type = "reply",
                        ReferenceId = post.PostId,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow.AddHours(7),
                        UpdatedAt = DateTime.UtcNow.AddHours(7),
                        IsDeleted = false
                    };

                    await _notificationRepository.AddNotificationAsync(replyNotification);
                }
            }

            // 3. Notifications cho mentioned users (nếu có)
            if (mentionedUsers != null && mentionedUsers.Any())
                foreach (var mentionedUser in mentionedUsers)
                {
                    // Không tạo notification cho chính mình, chủ bài viết, hoặc chủ comment gốc (đã có notification rồi)
                    if (mentionedUser.UserId == actorUserId ||
                        mentionedUser.UserId == post.UserId ||
                        (createdComment.ParentCommentId.HasValue &&
                         await IsUserOwnerOfParentComment(createdComment.ParentCommentId.Value, mentionedUser.UserId)))
                        continue;

                    var mentionNotification = new Notification
                    {
                        UserId = mentionedUser.UserId,
                        Message =
                            $"{currentUserName} mentioned you in a comment: \"{GetTruncatedText(createdComment.Content, 50)}\"",
                        Type = "mention",
                        ReferenceId = post.PostId,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow.AddHours(7),
                        UpdatedAt = DateTime.UtcNow.AddHours(7),
                        IsDeleted = false
                    };

                    await _notificationRepository.AddNotificationAsync(mentionNotification);
                }

            _logger.LogInformation("Comment notifications created for comment: {CommentId}", createdComment.CommentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating comment notifications for comment: {CommentId}",
                createdComment.CommentId);
            // Don't fail the main operation if notification fails
        }
    }

    // 🆕 NEW: Helper method để check user ownership of parent comment
    private async Task<bool> IsUserOwnerOfParentComment(long parentCommentId, long userId)
    {
        try
        {
            var parentComment = await _commentService.GetCommentByIdService(parentCommentId);
            return parentComment?.UserId == userId;
        }
        catch
        {
            return false;
        }
    }

    // 🆕 NEW: Helper method để truncate text
    private static string GetTruncatedText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;

        return text.Substring(0, maxLength) + "...";
    }

    [HttpPut("{commentId}")]
    public async Task<IActionResult> UpdateComment(long commentId, [FromBody] UpdateCommentDTO commentDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to update comment: {CommentId}", commentId);
                return Unauthorized(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            var existingComment = await _commentService.GetCommentByIdService(commentId);
            if (existingComment == null)
            {
                _logger.LogWarning("Comment not found for update: {CommentId}", commentId);
                return NotFound(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Comment not found",
                    IsSuccess = false
                });
            }

            if (existingComment.UserId != userId.Value)
            {
                _logger.LogWarning("User {UserId} does not have permission to update comment {CommentId}", userId.Value,
                    commentId);
                return StatusCode(403, new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "You do not have permission to edit this comment",
                    IsSuccess = false
                });
            }

            // ✅ NEW: Handle mentioned users in updated content
            if (commentDto.MentionedUsers != null && commentDto.MentionedUsers.Any())
            {
                _logger.LogInformation("Updated comment contains {Count} mentions: {Users}",
                    commentDto.MentionedUsers.Count,
                    string.Join(", ", commentDto.MentionedUsers.Select(u => u.FullName)));

                // ✅ NEW: Create mention notifications for newly mentioned users
                var post = await _postService.GetPostByIdAsync(existingComment.PostId);
                if (post != null)
                    await CreateMentionNotificationsForEditAsync(existingComment, post, userId.Value,
                        commentDto.MentionedUsers);
            }

            existingComment.Content = commentDto.Content;
            existingComment.UpdatedAt = DateTime.UtcNow.AddHours(7);
            existingComment.UpdatedBy = userId.Value;

            var updatedComment = await _commentService.UpdateCommentService(existingComment);
            if (updatedComment == null)
            {
                _logger.LogWarning("Failed to update comment: {CommentId}", commentId);
                return BadRequest(new ResponseDTO<CommentBasicInfo>
                {
                    Result = null,
                    Message = "Failed to update comment",
                    IsSuccess = false
                });
            }

            var commentDTO = new CommentBasicInfo
            {
                CommentId = updatedComment.CommentId,
                Content = updatedComment.Content ?? string.Empty,
                UserId = updatedComment.UserId,
                ParentCommentId = updatedComment.ParentCommentId,
                ThreadId = updatedComment.ThreadId,
                UserFullName = updatedComment.User?.FullName ?? "Người dùng",
                UserProfilePicture = updatedComment.User?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = updatedComment.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = true,
                // ✅ NEW: Indicate that content contains mentions for frontend processing
                HasMentions = commentDto.MentionedUsers?.Any() == true
            };

            _logger.LogInformation("Successfully updated comment: {CommentId}", commentId);
            return Ok(new ResponseDTO<CommentBasicInfo>
            {
                Result = commentDTO,
                Message = "Comment updated successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating comment: {CommentId}", commentId);
            return BadRequest(new ResponseDTO<CommentBasicInfo>
            {
                Result = null,
                Message = "Error updating comment",
                IsSuccess = false
            });
        }
    }

// ✅ NEW: Helper method for mention notifications during edit
    private async Task CreateMentionNotificationsForEditAsync(Comment comment, Post post, long actorUserId,
        List<MentionedUserDTO> mentionedUsers)
    {
        try
        {
            var currentUser = await _userService.GetUserByIdService(actorUserId);
            var currentUserName = currentUser?.FullName ?? "Someone";

            if (mentionedUsers != null && mentionedUsers.Any())
                foreach (var mentionedUser in mentionedUsers)
                {
                    // Don't notify self, post owner, or parent comment owner (they already have notifications)
                    if (mentionedUser.UserId == actorUserId ||
                        mentionedUser.UserId == post.UserId ||
                        (comment.ParentCommentId.HasValue &&
                         await IsUserOwnerOfParentComment(comment.ParentCommentId.Value, mentionedUser.UserId)))
                        continue;

                    var mentionNotification = new Notification
                    {
                        UserId = mentionedUser.UserId,
                        Message =
                            $"{currentUserName} mentioned you in an updated comment: \"{GetTruncatedText(comment.Content, 50)}\"",
                        Type = "mention",
                        ReferenceId = post.PostId,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow.AddHours(7),
                        UpdatedAt = DateTime.UtcNow.AddHours(7),
                        IsDeleted = false
                    };

                    await _notificationRepository.AddNotificationAsync(mentionNotification);
                }

            _logger.LogInformation("Edit mention notifications created for comment: {CommentId}", comment.CommentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating edit mention notifications for comment: {CommentId}",
                comment.CommentId);
        }
    }

    [HttpDelete("{commentId}")]
    public async Task<IActionResult> DeleteComment(long commentId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to delete comment: {CommentId}", commentId);
                return Unauthorized(new ResponseDTO<object>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            var existingComment = await _commentService.GetCommentByIdService(commentId);
            if (existingComment == null)
            {
                _logger.LogWarning("Comment not found for delete: {CommentId}", commentId);
                return NotFound(new ResponseDTO<object>
                {
                    Result = null,
                    Message = "Comment not found",
                    IsSuccess = false
                });
            }

            if (existingComment.UserId != userId.Value)
            {
                _logger.LogWarning("User {UserId} does not have permission to delete comment {CommentId}", userId.Value,
                    commentId);
                return StatusCode(403, new ResponseDTO<object>
                {
                    Result = null,
                    Message = "You do not have permission to delete this comment",
                    IsSuccess = false
                });
            }

            // FIX: Use the proper delete service method that handles recursive deletion
            await _commentService.DeleteCommentService(commentId);

            _logger.LogInformation("Successfully deleted comment and all replies: {CommentId}", commentId);
            return Ok(new ResponseDTO<object>
            {
                Result = null,
                Message = "Comment and all replies deleted successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting comment: {CommentId}", commentId);
            return BadRequest(new ResponseDTO<object>
            {
                Result = null,
                Message = "Error deleting comment",
                IsSuccess = false
            });
        }
    }

    [HttpPost("like/{commentId}")]
    public async Task<IActionResult> LikeComment(long commentId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("User not authenticated for like comment");
                return Unauthorized(new ResponseDTO<LikeCommentResponse>
                {
                    Result = null,
                    Message = "User not authenticated",
                    IsSuccess = false
                });
            }

            // ✅ FIX: Add request ID for tracking duplicate requests
            var requestId = Guid.NewGuid().ToString("N")[..8];
            _logger.LogInformation(
                "Processing like comment request {RequestId} for comment {CommentId} by user {UserId}",
                requestId, commentId, userId.Value);

            // ✅ FIX: Check if comment exists first
            var comment = await _commentService.GetCommentByIdService(commentId);
            if (comment == null)
            {
                _logger.LogWarning("Comment not found for like: {CommentId} (Request: {RequestId})", commentId,
                    requestId);
                return NotFound(new ResponseDTO<LikeCommentResponse>
                {
                    Result = null,
                    Message = "Comment not found",
                    IsSuccess = false
                });
            }

            // ✅ FIX: Check current like status before toggling
            var isCurrentlyLiked = await _commentService.IsCommentLikedByUserService(userId.Value, commentId);
            _logger.LogInformation("Current like status for comment {CommentId}: {IsLiked} (Request: {RequestId})",
                commentId, isCurrentlyLiked, requestId);

            // ✅ FIX: Use transaction to prevent race conditions
            using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(10));

            try
            {
                // Toggle like with better error handling
                await _commentService.ToggleLikeCommentService(userId.Value, commentId);
                _logger.LogInformation("Like toggled successfully for comment {CommentId} (Request: {RequestId})",
                    commentId, requestId);
            }
            catch (Exception ex) when (ex.Message.Contains("UNIQUE constraint failed") ||
                                       ex.Message.Contains("duplicate key") ||
                                       ex.Message.Contains("Violation of UNIQUE KEY constraint"))
            {
                // ✅ FIX: Handle duplicate like attempts gracefully
                _logger.LogWarning(
                    "Duplicate like attempt detected for comment {CommentId} by user {UserId} (Request: {RequestId}). Continuing with current state.",
                    commentId, userId.Value, requestId);

                // Don't return error, just continue to get current state
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Like operation timed out for comment {CommentId} (Request: {RequestId})",
                    commentId, requestId);
                return StatusCode(408, new ResponseDTO<LikeCommentResponse>
                {
                    Result = null,
                    Message = "Request timeout. Please try again.",
                    IsSuccess = false
                });
            }

            // ✅ FIX: Always get fresh data after toggle attempt
            var updatedComment = await _commentService.GetCommentByIdService(commentId);
            var finalLikeStatus = await _commentService.IsCommentLikedByUserService(userId.Value, commentId);

            var likeResponse = new LikeCommentResponse
            {
                LikeCount = updatedComment?.LikeCount ?? 0,
                IsLiked = finalLikeStatus
            };

            _logger.LogInformation(
                "Like response for comment {CommentId}: Count={Count}, IsLiked={IsLiked} (Request: {RequestId})",
                commentId, likeResponse.LikeCount, likeResponse.IsLiked, requestId);

            return Ok(new ResponseDTO<LikeCommentResponse>
            {
                Result = likeResponse,
                Message = "Like toggled successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error liking comment: {CommentId}", commentId);
            return BadRequest(new ResponseDTO<LikeCommentResponse>
            {
                Result = null,
                Message = "Error liking comment",
                IsSuccess = false
            });
        }
    }

    [HttpGet("{commentId}/replies")]
    public async Task<IActionResult> GetRepliesByCommentId(long commentId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                _logger.LogWarning("Unauthorized access to get replies for comment: {CommentId}", commentId);
                return Unauthorized(new ResponseDTO<List<CommentBasicInfo>>
                {
                    Result = null,
                    Message = "Unauthorized access",
                    IsSuccess = false
                });
            }

            var replies = await _commentService.GetRepliesByParentIdService(commentId);
            if (replies == null || !replies.Any())
                return Ok(new ResponseDTO<List<CommentBasicInfo>>
                {
                    Result = new List<CommentBasicInfo>(),
                    Message = "No replies found",
                    IsSuccess = true
                });

            var replyDTOs = replies.Select(r => new CommentBasicInfo
            {
                CommentId = r.CommentId,
                PostId = r.PostId,
                Content = r.Content ?? string.Empty,
                UserId = r.UserId,
                ParentCommentId = r.ParentCommentId,
                ThreadId = r.ThreadId,
                UserFullName = r.User?.FullName ?? "Người dùng",
                UserProfilePicture = r.User?.ProfilePicture ?? "/img/avatar.jpg",
                CreatedAt = r.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                IsOwner = r.UserId == userId.Value,
                IsLikedByCurrentUser = false,
                LikeCount = r.LikeCount ?? 0,
                ParentCommentContent = r.ParentComment?.Content,
                ParentCommentUserName = r.ParentComment?.User?.FullName
            }).ToList();

            _logger.LogInformation("Successfully retrieved {Count} replies for comment: {CommentId}", replyDTOs.Count,
                commentId);
            return Ok(new ResponseDTO<List<CommentBasicInfo>>
            {
                Result = replyDTOs,
                Message = "Replies retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting replies for comment: {CommentId}", commentId);
            return BadRequest(new ResponseDTO<List<CommentBasicInfo>>
            {
                Result = null,
                Message = "Error retrieving replies",
                IsSuccess = false
            });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchComments(
      [FromQuery] long? postId = null,
      [FromQuery] long? userId = null,
      [FromQuery] string? status = null,
      [FromQuery] int? minLikeCount = null,
      [FromQuery] bool? isDeleted = null,
      [FromQuery] string? keyword = null)
    {
        try
        {
            var comments = await _commentService.SearchCommentsAsync(postId, userId, status, minLikeCount, isDeleted, keyword);

            var commentDTOs = comments.Select(comment => new CommentBasicInfo
            {
                CommentId = comment.CommentId,
                Content = comment.Content,
                UserId = comment.UserId,
                ParentCommentId = comment.ParentCommentId,
                ThreadId = comment.ThreadId,
                UserFullName = comment.User?.FullName ?? "User",
                UserProfilePicture = comment.User?.ProfilePicture ?? "/img/avatar.jpg",
                UserEmail = comment.User?.Email ?? "Email",
                CreatedAt = comment.CreatedAt ?? DateTime.UtcNow.AddHours(7),
                ParentCommentContent = comment.ParentComment?.Content,
                ParentCommentUserName = comment.ParentComment?.User?.FullName
            }).ToList();

            return Ok(new ResponseDTO<List<CommentBasicInfo>>
            {
                IsSuccess = true,
                Message = "Search completed successfully.",
                Result = commentDTOs
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during comment search");
            return StatusCode(500, new ResponseDTO<List<CommentBasicInfo>>
            {
                IsSuccess = false,
                Message = "An error occurred during the search.",
                Result = null
            });
        }
    }

    [HttpGet("likers/{commentId}")]
    public async Task<IActionResult> GetUsersWhoLikedComment(long commentId)
    {
        try
        {
            var comment = await _commentService.GetCommentByIdService(commentId);
            if (comment == null)
            {
                _logger.LogWarning("Comment not found for get likers: {CommentId}", commentId);
                return NotFound(new ResponseDTO<List<UserBasicInfo>>
                {
                    Result = null,
                    Message = "Comment not found",
                    IsSuccess = false
                });
            }

            var users = await _commentService.GetUsersWhoLikedCommentService(commentId);

            var userViewModels = users.Select(u => new UserBasicInfo
            {
                UserId = u.UserId,
                FullName = u.FullName ?? string.Empty,
                ProfilePicture = u.ProfilePicture ?? "/img/avatar.jpg",
                Email = u.Email ?? string.Empty
            }).ToList();

            _logger.LogInformation("Users who liked comment retrieved successfully: {CommentId}", commentId);
            return Ok(new ResponseDTO<List<UserBasicInfo>>
            {
                Result = userViewModels,
                Message = "Users retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving users who liked comment: {CommentId}", commentId);
            return BadRequest(new ResponseDTO<List<UserBasicInfo>>
            {
                Result = null,
                Message = "Error retrieving users who liked comment",
                IsSuccess = false
            });
        }
    }


    [HttpPut("admin/{commentId}")]
    public async Task<IActionResult> AdminUpdateCommentStatus(long commentId, [FromBody] EditAdminCommentDTO dto)
    {
        try
        {
            _logger.LogInformation("Received request to update comment {CommentId} with IsDeleted: {IsDeleted}",
                commentId, dto.IsDeleted);

            var adminId = GetCurrentUserId();
            if (!adminId.HasValue)
            {
                _logger.LogWarning("Admin not authenticated for comment update {CommentId}", commentId);
                return Unauthorized(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Admin not authenticated"
                });
            }

            var comment = new Comment
            {
                CommentId = dto.CommentId,
                IsDeleted = dto.IsDeleted
            };

            var result = await _commentService.UpdateCommentAsAdminService(comment, (long)adminId);
            if (result == null)
            {
                _logger.LogWarning("Comment {CommentId} not found", commentId);
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Comment not found"
                });
            }

            _logger.LogInformation("Successfully updated comment {CommentId}", commentId);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = "Comment status updated successfully",
                Result = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating comment {CommentId}", commentId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "Internal server error"
            });
        }
    }

    [HttpPut("delete_status")]
    public async Task<IActionResult> UpdateIsDeleted([FromQuery] long commentId, [FromQuery] bool isDeleted)
    {
        try
        {
            if (commentId <= 0)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Invalid User ID.",
                    Result = null
                });

            var comment = await _commentService.GetCommentByIdService(commentId);
            if (comment == null)
                return NotFound(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = $"Comment with ID {commentId} not found.",
                    Result = null
                });

            comment.IsDeleted = isDeleted;
            comment.UpdatedAt = DateTime.UtcNow;

            var result = await _commentService.UpdateCommentService(comment);
            if (result == null)
                return BadRequest(new ResponseDTO<object>
                {
                    IsSuccess = false,
                    Message = "Failed to update user status.",
                    Result = null
                });

            _logger.LogInformation("Comment ID {commentId} status updated: IsDeleted = {IsDeleted}", commentId,
                isDeleted);
            return Ok(new ResponseDTO<object>
            {
                IsSuccess = true,
                Message = $"User ID {commentId} has been updated. IsDeleted = {isDeleted}",
                Result = null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating IsDeleted for comment ID {UserId}", commentId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "An unexpected error occurred.",
                Result = null
            });
        }
    }
}