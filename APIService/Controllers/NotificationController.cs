using APIService.DTO;
using Library.Repository.Interface;
using Microsoft.AspNetCore.Mvc;
using Models;

namespace APIService.Controllers;

[Route("api/[controller]")]
[ApiController]
public class NotificationController : ControllerBase
{
    private readonly ILogger<NotificationController> _logger;
    private readonly INotificationRepository _notificationRepository;

    public NotificationController(INotificationRepository notificationRepository,
        ILogger<NotificationController> logger)
    {
        _notificationRepository = notificationRepository;
        _logger = logger;
    }

    // Lấy danh sách thông báo theo UserId
    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetNotificationsByUserId(int userId)
    {
        try
        {
            var notifications = await _notificationRepository.GetNotificationsByUserIdsAsync(userId);
            if (notifications == null || notifications.Count == 0)
                return Ok(new ResponseDTO<List<NotificationDTO>>
                {
                    Result = new List<NotificationDTO>(),
                    Message = "No notifications found",
                    IsSuccess = true
                });

            var notificationDTOs = notifications.Select(n => MapToDTO(n)).ToList();

            return Ok(new ResponseDTO<List<NotificationDTO>>
            {
                Result = notificationDTOs,
                Message = "Notifications retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving notifications for user {UserId}", userId);
            return BadRequest(new ResponseDTO<List<NotificationDTO>>
            {
                Result = null,
                Message = "Error retrieving notifications",
                IsSuccess = false
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> AddNotification([FromBody] NotificationDTO notificationDTO)
    {
        if (notificationDTO == null)
            return BadRequest("Dữ liệu không hợp lệ.");

        var notification = MapToModel(notificationDTO);
        var createdNotification = await _notificationRepository.AddNotificationAsync(notification);
        if (createdNotification == null)
            return BadRequest("Không thể thêm thông báo.");

        return CreatedAtAction(nameof(GetNotificationById), new { notificationId = createdNotification.NotificationId },
            MapToDTO(createdNotification));
    }

    // Lấy thông báo theo NotificationId
    [HttpGet("{notificationId}")]
    public async Task<IActionResult> GetNotificationById(int notificationId)
    {
        try
        {
            var notification = await _notificationRepository.GetNotificationByIdAsync(notificationId);
            if (notification == null)
                return NotFound(new ResponseDTO<NotificationDTO>
                {
                    Result = null,
                    Message = "Notification not found",
                    IsSuccess = false
                });

            return Ok(new ResponseDTO<NotificationDTO>
            {
                Result = MapToDTO(notification),
                Message = "Notification retrieved successfully",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving notification {NotificationId}", notificationId);
            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Error retrieving notification",
                IsSuccess = false
            });
        }
    }


    [HttpPost("like-notification")]
    public async Task<IActionResult> CreateLikeNotification([FromBody] CreateActivityNotificationDTO request)
    {
        try
        {
            // Không tạo thông báo nếu người dùng like chính bài viết của mình
            if (request.ActorUserId == request.TargetUserId)
                return Ok(new ResponseDTO<string>
                {
                    Result = "No notification needed for self-action",
                    IsSuccess = true
                });

            var notification = new Notification
            {
                UserId = request.TargetUserId, // Người chủ bài viết
                Message = $"{request.ActorUserName} liked your post",
                Type = "like",
                ReferenceId = request.PostId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                IsDeleted = false
            };

            var createdNotification = await _notificationRepository.AddNotificationAsync(notification);

            if (createdNotification != null)
            {
                _logger.LogInformation("Like notification created for user {UserId} by {ActorUserId}",
                    request.TargetUserId, request.ActorUserId);

                return Ok(new ResponseDTO<NotificationDTO>
                {
                    Result = MapToDTO(createdNotification),
                    Message = "Like notification created successfully",
                    IsSuccess = true
                });
            }

            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Failed to create like notification",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating like notification");
            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Error creating like notification",
                IsSuccess = false
            });
        }
    }


    [HttpPost("comment-notification")]
    public async Task<IActionResult> CreateCommentNotification([FromBody] CreateCommentNotificationDTO request)
    {
        try
        {
            // Không tạo thông báo nếu người dùng comment chính bài viết của mình
            if (request.ActorUserId == request.PostOwnerUserId)
                return Ok(new ResponseDTO<string>
                {
                    Result = "No notification needed for self-action",
                    IsSuccess = true
                });

            var notification = new Notification
            {
                UserId = request.PostOwnerUserId, // Người chủ bài viết
                Message =
                    $"{request.ActorUserName} commented on your post: \"{GetTruncatedText(request.CommentContent, 50)}\"",
                Type = "comment",
                ReferenceId = request.PostId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                IsDeleted = false
            };

            var createdNotification = await _notificationRepository.AddNotificationAsync(notification);

            if (createdNotification != null)
            {
                _logger.LogInformation("Comment notification created for user {UserId} by {ActorUserId}",
                    request.PostOwnerUserId, request.ActorUserId);

                return Ok(new ResponseDTO<NotificationDTO>
                {
                    Result = MapToDTO(createdNotification),
                    Message = "Comment notification created successfully",
                    IsSuccess = true
                });
            }

            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Failed to create comment notification",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating comment notification");
            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Error creating comment notification",
                IsSuccess = false
            });
        }
    }


    [HttpPost("reply-notification")]
    public async Task<IActionResult> CreateReplyNotification([FromBody] CreateReplyNotificationDTO request)
    {
        try
        {
            // Không tạo thông báo nếu người dùng reply chính comment của mình
            if (request.ActorUserId == request.ParentCommentOwnerUserId)
                return Ok(new ResponseDTO<string>
                {
                    Result = "No notification needed for self-action",
                    IsSuccess = true
                });

            var notification = new Notification
            {
                UserId = request.ParentCommentOwnerUserId, // Người chủ comment gốc
                Message =
                    $"{request.ActorUserName} replied to your comment: \"{GetTruncatedText(request.ReplyContent, 50)}\"",
                Type = "reply",
                ReferenceId = request.PostId, // Reference về bài viết chứa comment
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                IsDeleted = false
            };

            var createdNotification = await _notificationRepository.AddNotificationAsync(notification);

            if (createdNotification != null)
            {
                _logger.LogInformation("Reply notification created for user {UserId} by {ActorUserId}",
                    request.ParentCommentOwnerUserId, request.ActorUserId);

                return Ok(new ResponseDTO<NotificationDTO>
                {
                    Result = MapToDTO(createdNotification),
                    Message = "Reply notification created successfully",
                    IsSuccess = true
                });
            }

            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Failed to create reply notification",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating reply notification");
            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Error creating reply notification",
                IsSuccess = false
            });
        }
    }


    [HttpPost("share-notification")]
    public async Task<IActionResult> CreateShareNotification([FromBody] CreateActivityNotificationDTO request)
    {
        try
        {
            // Không tạo thông báo nếu người dùng share chính bài viết của mình
            if (request.ActorUserId == request.TargetUserId)
                return Ok(new ResponseDTO<string>
                {
                    Result = "No notification needed for self-action",
                    IsSuccess = true
                });

            var notification = new Notification
            {
                UserId = request.TargetUserId, // Người chủ bài viết gốc
                Message = $"{request.ActorUserName} shared your post",
                Type = "share",
                ReferenceId = request.PostId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                IsDeleted = false
            };

            var createdNotification = await _notificationRepository.AddNotificationAsync(notification);

            if (createdNotification != null)
            {
                _logger.LogInformation("Share notification created for user {UserId} by {ActorUserId}",
                    request.TargetUserId, request.ActorUserId);

                return Ok(new ResponseDTO<NotificationDTO>
                {
                    Result = MapToDTO(createdNotification),
                    Message = "Share notification created successfully",
                    IsSuccess = true
                });
            }

            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Failed to create share notification",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating share notification");
            return BadRequest(new ResponseDTO<NotificationDTO>
            {
                Result = null,
                Message = "Error creating share notification",
                IsSuccess = false
            });
        }
    }


    [HttpPut("mark-read/{notificationId}")]
    public async Task<IActionResult> MarkNotificationAsRead(long notificationId)
    {
        try
        {
            var notification = await _notificationRepository.GetNotificationByIdAsync((int)notificationId);
            if (notification == null)
                return NotFound(new ResponseDTO<string>
                {
                    Result = null,
                    Message = "Notification not found",
                    IsSuccess = false
                });

            notification.IsRead = true;
            notification.UpdatedAt = DateTime.UtcNow;

            var updatedNotification = await _notificationRepository.UpdateNotificationAsync(notification);

            if (updatedNotification != null)
                return Ok(new ResponseDTO<string>
                {
                    Result = "Notification marked as read",
                    Message = "Success",
                    IsSuccess = true
                });

            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Failed to mark notification as read",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification as read {NotificationId}", notificationId);
            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Error marking notification as read",
                IsSuccess = false
            });
        }
    }


    [HttpPut("mark-all-read/{userId}")]
    public async Task<IActionResult> MarkAllNotificationsAsRead(int userId)
    {
        try
        {
            var result = await _notificationRepository.MarkAllAsReadAsync(userId);

            if (result)
                return Ok(new ResponseDTO<string>
                {
                    Result = "All notifications marked as read",
                    Message = "Success",
                    IsSuccess = true
                });

            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Failed to mark all notifications as read",
                IsSuccess = false
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking all notifications as read for user {UserId}", userId);
            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Error marking all notifications as read",
                IsSuccess = false
            });
        }
    }


    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteNotification(int id)
    {
        try
        {
            await _notificationRepository.DeleteNotificationAsync(id);
            return Ok(new ResponseDTO<string>
            {
                Result = "Notification deleted successfully",
                Message = "Success",
                IsSuccess = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting notification {NotificationId}", id);
            return BadRequest(new ResponseDTO<string>
            {
                Result = null,
                Message = "Error deleting notification",
                IsSuccess = false
            });
        }
    }

    // Helper Methods
    // Hàm chuyển từ Model -> DTO
    private static NotificationDTO MapToDTO(Notification notification)
    {
        return new NotificationDTO
        {
            NotificationId = notification.NotificationId,
            UserId = notification.UserId,
            Message = notification.Message,
            IsRead = notification.IsRead,
            Type = notification.Type,
            ReferenceId = notification.ReferenceId,
            CreatedAt = notification.CreatedAt,
            UpdatedAt = notification.UpdatedAt,
            UpdatedBy = notification.UpdatedBy,
            DeletedBy = notification.DeletedBy,
            IsDeleted = notification.IsDeleted
        };
    }

    // Hàm chuyển từ DTO -> Model
    private static Notification MapToModel(NotificationDTO notificationDTO)
    {
        return new Notification
        {
            NotificationId = notificationDTO.NotificationId,
            UserId = notificationDTO.UserId,
            Message = notificationDTO.Message,
            IsRead = notificationDTO.IsRead,
            Type = notificationDTO.Type,
            ReferenceId = notificationDTO.ReferenceId,
            CreatedAt = notificationDTO.CreatedAt,
            UpdatedAt = notificationDTO.UpdatedAt,
            UpdatedBy = notificationDTO.UpdatedBy,
            DeletedBy = notificationDTO.DeletedBy,
            IsDeleted = notificationDTO.IsDeleted
        };
    }

    private static string GetTruncatedText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;

        return text.Substring(0, maxLength) + "...";
    }
}