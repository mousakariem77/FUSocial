using APIService.DTO;
using Library.Repository.Interface;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[Route("api/[controller]")]
[ApiController]
public class FriendController : ControllerBase
{
    private readonly IFriendService _friendService;
    private readonly ILogger<FriendController> _logger; // Thêm logger
    private readonly INotificationRepository _notificationRepository; // Thêm notification repository

    public FriendController(
        IFriendService friendService,
        INotificationRepository notificationRepository, // Inject notification repository
        ILogger<FriendController> logger) // Inject logger
    {
        _friendService = friendService;
        _notificationRepository = notificationRepository;
        _logger = logger;
    }

    // Lấy danh sách bạn bè của 1 user
    [HttpGet("Getlistfriends/{userId}")]
    public async Task<IActionResult> GetFriendsByUserId(int userId)
    {
        var friends = await _friendService.GetFriendsByUserIdServiceAsync(userId);

        var friendDTOs = friends.Select(f => new FriendDTO
        {
            FriendId = f.FriendId,
            UserId1 = f.UserId1,
            UserId2 = f.UserId2,
            Status = f.Status,
            CreatedAt = f.CreatedAt,
            UserId1Navigation = f.UserId1Navigation,
            UserId2Navigation = f.UserId2Navigation
        }).ToList();

        return Ok(new ResponseDTO<List<FriendDTO>>
        {
            IsSuccess = true,
            Result = friendDTOs,
            Message = "Get list friends successfully!"
        });
    }

// Gửi lời mời kết bạn
    [HttpPost("send-request")]
    public async Task<IActionResult> SendFriendRequest(int senderId, int receiverId, string senderName = "Someone")
    {
        try
        {
            _logger.LogInformation("Friend request: {SenderId} -> {ReceiverId}, SenderName: {SenderName}",
                senderId, receiverId, senderName);

            if (senderId == receiverId)
                return BadRequest("You cannot send a friend request to yourself.");

            // Gửi friend request
            var friendRequest = await _friendService.SendFriendRequestServiceAsync(senderId, receiverId);
            if (friendRequest == null)
                return BadRequest($"Cannot send friend request between {senderId} and {receiverId}.");

            // Tạo notification cho người nhận - FIXED VERSION
            var notification = new Notification
            {
                UserId = receiverId, // Người nhận thông báo
                Message = $"{senderName} sent you a friend request", // SỬ DỤNG senderName từ parameter
                Type = "Friend",
                ReferenceId = senderId, // ID của người gửi (để frontend có thể xử lý accept/decline)
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                UpdatedAt = DateTime.UtcNow.AddHours(7),
                IsDeleted = false
            };

            var createdNotification = await _notificationRepository.AddNotificationAsync(notification);

            if (createdNotification != null)
                _logger.LogInformation(
                    "Friend request notification created successfully for user {ReceiverId} by {SenderId}",
                    receiverId, senderId);
            else
                _logger.LogWarning("Failed to create friend request notification for user {ReceiverId} by {SenderId}",
                    receiverId, senderId);

            return Ok(new ResponseDTO<FriendDTO>
            {
                IsSuccess = true,
                Result = new FriendDTO
                {
                    FriendId = friendRequest.FriendId,
                    UserId1 = friendRequest.UserId1,
                    UserId2 = friendRequest.UserId2,
                    Status = friendRequest.Status,
                    CreatedAt = friendRequest.CreatedAt
                },
                Message = "Friend request sent successfully!"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SendFriendRequest for {SenderId} -> {ReceiverId}", senderId, receiverId);
            return StatusCode(500, new ResponseDTO<object>
            {
                IsSuccess = false,
                Message = "An error occurred while sending friend request: " + ex.Message
            });
        }
    }

    [HttpGet("isFriend/{userId1}vs{userId2}")]
    public async Task<IActionResult> IsFriend(int userId1, int userId2)
    {
        var friends = await _friendService.GetFriendByUsersServiceAsync(userId1, userId2);
        if (friends == null) return NotFound(new { message = "No friendship found between these users." });
        return Ok(new FriendDTO
        {
            FriendId = friends.FriendId,
            UserId1 = friends.UserId1,
            UserId2 = friends.UserId2,
            Status = friends.Status,
            CreatedAt = friends.CreatedAt
        });
    }

    // Chấp nhận lời mời kết bạn
    [HttpPut("accept-request")]
    public async Task<IActionResult> AcceptFriendRequest(int user1, int user2)
    {
        var friend = await _friendService.AcceptFriendRequestServiceAsync(user1, user2);
        if (friend == null) return BadRequest($"Không thể chấp nhận lời mời kết bạn giữa {user1}, {user2}.");

        return Ok(new FriendDTO
        {
            FriendId = friend.FriendId,
            UserId1 = friend.UserId1,
            UserId2 = friend.UserId2,
            Status = friend.Status,
            CreatedAt = friend.CreatedAt
        });
    }

    // Từ chối lời mời kết bạn
    [HttpPut("reject-request")]
    public async Task<IActionResult> RejectFriendRequest(int user1, int user2)
    {
        await _friendService.RejectFriendRequestServiceAsync(user1, user2);
        return Ok("Lời mời kết bạn đã bị từ chối.");
    }

    // Xóa bạn bè
    [HttpDelete("delete-friend")]
    public async Task<IActionResult> DeleteFriend(int user1, int user2)
    {
        await _friendService.DeleteFriendsByUserIdServiceAsync(user1, user2);
        return Ok("Đã xóa bạn bè.");
    }
}