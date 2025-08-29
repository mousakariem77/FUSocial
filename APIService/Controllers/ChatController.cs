using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.IService;

namespace APIService.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IFriendService _friendService;
    private readonly ILogger<ChatController> _logger;
    private readonly IMessageService _messageService;
    private readonly TokenService _tokenService;

    public ChatController(
        IConfiguration configuration,
        TokenService tokenService,
        IFriendService friendService,
        IMessageService messageService,
        ILogger<ChatController> logger)
    {
        _friendService = friendService;
        _messageService = messageService;
        _tokenService = tokenService;
        _logger = logger;
    }

    private long? GetUserId()
    {
        var token = Request.Cookies["AuthToken"] ??
                    Request.Headers["Authorization"].FirstOrDefault()?.Replace("Bearer ", "");
        ;

        if (string.IsNullOrEmpty(token)) return null;
        var currentUserId = _tokenService.GetIdFromToken(token);
        return currentUserId;
    }


    // [HttpPost("AddMessages")]
    // public async Task<IActionResult> AddMessages([FromBody] AddMessageRequest request)
    // {
    //     if (string.IsNullOrEmpty(request.Content)) return BadRequest("Content is empty");
    //     if (request.IsGroupMessage == true)
    //     {
    //         if (!request.GroupId.HasValue)
    //             return BadRequest(new { message = "GroupId không được để trống với tin nhắn nhóm" });
    //         var message = await _messageService.AddMessageService(request.SenderId, request.ReceiverId, request.Content);
    //         return Ok(new { message = "Gửi tin nhắn nhóm thành công." });
    //     }
    //     try
    //     {
    //         await _messageService.AddMessageService(request.SenderId, request.ReceiverId, request.Content);
    //         return Ok(new { message = "Sent message successfully." });
    //     }
    //     catch (Exception ex)
    //     {
    //         return StatusCode(500, new { error = "Error when sending", details = ex.Message });
    //     }
    // }
    [HttpGet("GetGroupMessages/{groupId}")]
    public async Task<IActionResult> GetGroupMessages(long groupId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Unauthorized access" });
        var messages = await _messageService.GetMessagesByGroupIdService(groupId);
        if (messages == null) return NotFound(new { message = "No messages found for this group" });
        return Ok(messages);
    }

    [HttpPost("AddMessagesGroup")]
    public async Task<IActionResult> AddMessagesGroup([FromBody] AddMessageGroupDTO request)
    {
        var message = await _messageService.AddMessageGroupService(
            request.SenderId, request.GroupId, request.Content, request.ReplyToMessageId);


        return Ok(new
        {
            message.MessageId,
            message.Content,
            message.Like,
            message.SenderId,
            message.ReplyToMessageId,
            message.GroupId
        });
    }

    [HttpPost("AddMessages")]
    public async Task<IActionResult> AddMessages([FromBody] AddMessageRequest request)
    {
        try
        {
            var message = await _messageService.AddMessageService(
                request.SenderId, request.ReceiverId, request.Content, request.ReplyToMessageId);
            return Ok(new
            {
                message.MessageId,
                message.ReceiverId, // Trả về ID người nhận
                content = message.Content, // Trả về nội dung tin nhắn 
                like = message.Like,
                senderId = message.SenderId,
                message.ReplyToMessageId
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Error when sending", details = ex.Message });
        }
    }

    [HttpGet("GetUsersWhoMessagedWithMe")]
    public async Task<IActionResult> GetUsersWhoMessagedWithMe()
    {
        var userId = GetUserId();
        Console.WriteLine(userId + " Get user who message with");
        if (userId == null) return Unauthorized(new { message = "Unauthorized access" });
        var users = await _messageService.GetUsersWhoMessagedWithMeService(GetUserId().Value);
        return Ok(users);
    }

    [HttpDelete("DeleteMessageById/{messageId}")]
    public async Task<bool> DeleteMessageByIdAsync(long messageId)
    {
        var userId = GetUserId();
        if (userId == null) return false;
        var result = await _messageService.DeleteMessageByIdService(messageId);
        return result;
    }

    [HttpDelete("DeleteAllMessagesBetweenUsersAsync")]
    public async Task<bool> DeleteAllMessagesBetweenUsersAsync(long userId1, long userId2)
    {
        var userId = GetUserId();
        if (userId == null) return false;
        var result = await _messageService.DeleteAllMessagesBetweenUsersService(userId1, userId2);
        return result;
    }

    [HttpDelete("DeleteMessagesForUserAsync")]
    public async Task<bool> DeleteMessagesForUserAsync(long userId1, long userId2)
    {
        var userId = GetUserId();
        if (userId == null) return false;
        var result = await _messageService.DeleteMessagesForUserService(userId1, userId2);
        return result;
    }

    [HttpGet("{receiverId}")]
    public async Task<IActionResult> GetMessagesByUserId([FromRoute] long receiverId)
    {
        var userId = GetUserId();
        Console.WriteLine(userId + " o get message");
        if (userId == null) return Unauthorized(new { message = "Unauthorized access" });
        var messages =
            await _messageService.GetMessagesByUserIdsService(GetUserId().Value, receiverId, GetUserId().Value);
        if (messages == null) return Unauthorized(new { message = "Message not found" });
        return Ok(messages);
    }

    [HttpPut("EditMessage")]
    public async Task<IActionResult> EditMessage([FromBody] EditMessageRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Unauthorized access" });
        try
        {
            var result =
                await _messageService.UpdateMessageService(request.MessageId, userId.Value, request.NewContent);
            if (!result) return BadRequest(new { message = "Edit failed or not allowed" });
            return Ok(new { message = "Message edited successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Error when editing", details = ex.Message });
        }
    }

    [HttpPut("LikeMessage")]
    public async Task<IActionResult> LikeMessage([FromBody] LikeMessageRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();
        var result = await _messageService.LikeMessageService(request.MessageId, userId.Value);
        if (!result) return BadRequest(new { message = "Like failed" });

        return Ok(new { message = "Liked" });
    }

    [HttpPut("UnlikeMessage")]
    public async Task<IActionResult> UnlikeMessage([FromBody] LikeMessageRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();
        var result = await _messageService.UnlikeMessageService(request.MessageId, userId.Value);
        if (!result) return BadRequest(new { message = "Unlike failed" });


        return Ok(new { message = "Unliked" });
    }

    [HttpGet("GetMessageById/{id}")]
    public async Task<IActionResult> GetMessageById(long id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Unauthorized access" });
        var message = await _messageService.GetMessageByIdService(id);
        if (message == null) return NotFound(new { message = "Message not found" });
        return Ok(message);
    }
}