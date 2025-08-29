using APIService.DTO;
using APIService.Services;
using Microsoft.AspNetCore.Mvc;
using Models;
using Services.IService;

namespace APIService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeedbackController : ControllerBase
{
    private readonly IFeedbackService _feedbackService;
    private readonly ILogger<FeedbackController> _logger;
    private readonly TokenService _tokenService;

    public FeedbackController(IFeedbackService feedbackService,
        ILogger<FeedbackController> logger,
        TokenService tokenService)
    {
        _feedbackService = feedbackService;
        _logger = logger;
        _tokenService = tokenService;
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

    // User creates feedback
    [HttpPost]
    public async Task<ActionResult> CreateFeedback([FromBody] CreateFeedbackDTO feedbackDto)
    {
        var userId = GetTokenFromHeader();
        if (!userId.HasValue)
            return Unauthorized(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "User not authenticated",
                Result = null
            });

        try
        {
            var feedback = new Feedback
            {
                EventId = feedbackDto.EventId,
                UserId = userId.Value,
                FeedbackRate = feedbackDto.Rating,
                FeedbackComment = feedbackDto.Comment,
                CreateByUserId = userId.Value,
                CreateAt = DateTime.Now,
                IsDelete = false
            };

            var result = await _feedbackService.CreateFeedbackService(feedback);

            return Ok(new ResponseDTO<FeedbackDTO>
            {
                Result = ToDTO(result),
                IsSuccess = true,
                Message = "Feedback submitted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating feedback for event {EventId}", feedbackDto.EventId);
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    // Admin creates reply feedback
    [HttpPost("admin/reply")]
    public async Task<ActionResult> CreateAdminReply([FromBody] AdminReplyDTO replyDto)
    {
        var adminId = GetTokenFromHeader();
        if (!adminId.HasValue)
            return Unauthorized(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Admin not authenticated",
                Result = null
            });

        try
        {
            var adminReply = new Feedback
            {
                EventId = replyDto.EventId,
                UserId = replyDto.ReplyToUserId, // User being replied to
                FeedbackComment = replyDto.ReplyComment,
                CreateByAdminId = adminId.Value,
                CreateAt = DateTime.Now,
                IsDelete = false
            };

            var result = await _feedbackService.CreateFeedbackService(adminReply);

            return Ok(new ResponseDTO<FeedbackDTO>
            {
                Result = ToDTO(result),
                IsSuccess = true,
                Message = "Reply posted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating admin reply for event {EventId}", replyDto.EventId);
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    // Get all feedbacks for an event
    [HttpGet("event/{eventId}")]
    public async Task<ActionResult> GetEventFeedbacks(long eventId)
    {
        try
        {
            var feedbacks = await _feedbackService.GetFeedbacksByEventService(eventId);
            var dtos = feedbacks.Select(ToDTO).ToList();

            // Calculate statistics
            var userFeedbacks = feedbacks.Where(f => f.CreateByUserId.HasValue).ToList();
            var averageRating = userFeedbacks.Any()
                ? (int)Math.Round(userFeedbacks.Where(f => f.FeedbackRate.HasValue)
                    .Average(f => f.FeedbackRate.Value))
                : 0;

            var ratingDistribution = userFeedbacks
                .Where(f => f.FeedbackRate.HasValue)
                .GroupBy(f => f.FeedbackRate.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            return Ok(new ResponseDTO<FeedbackListResponse>
            {
                Result = new FeedbackListResponse
                {
                    Feedbacks = dtos,
                    AverageRating = averageRating,
                    TotalFeedbacks = userFeedbacks.Count,
                    RatingDistribution = ratingDistribution
                },
                IsSuccess = true,
                Message = "Success"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving feedbacks for event {EventId}", eventId);
            return BadRequest(new ResponseDTO<FeedbackListResponse>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    // Check if user has provided feedback
    [HttpGet("user/check/{eventId}")]
    public async Task<ActionResult> CheckUserFeedback(long eventId)
    {
        var userId = GetTokenFromHeader();
        if (!userId.HasValue)
            return Ok(new ResponseDTO<bool>
            {
                Result = false,
                IsSuccess = true,
                Message = "User not authenticated"
            });

        try
        {
            var hasProvidedFeedback = await _feedbackService.HasUserProvidedFeedbackService(userId.Value, eventId);

            return Ok(new ResponseDTO<bool>
            {
                Result = hasProvidedFeedback,
                IsSuccess = true,
                Message = "Check completed"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking user feedback for event {EventId}", eventId);
            return BadRequest(new ResponseDTO<bool>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = false
            });
        }
    }

    // Delete feedback (Admin only)
    [HttpDelete("{feedbackId}")]
    public async Task<ActionResult> DeleteFeedback(long feedbackId)
    {
        var adminId = GetTokenFromHeader();
        if (!adminId.HasValue)
            return Unauthorized(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = "Admin not authenticated",
                Result = null
            });

        try
        {
            await _feedbackService.DeleteFeedbackService(feedbackId, adminId.Value);
            return Ok(new ResponseDTO<string>
            {
                IsSuccess = true,
                Message = "Feedback deleted successfully",
                Result = "Feedback deleted"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting feedback with ID {FeedbackId}", feedbackId);
            return BadRequest(new ResponseDTO<string>
            {
                IsSuccess = false,
                Message = ex.Message,
                Result = null
            });
        }
    }

    private static FeedbackDTO ToDTO(Feedback entity)
    {
        return new FeedbackDTO
        {
            FeedbackId = entity.FeedbackId,
            EventId = entity.EventId,
            UserId = entity.UserId,
            UserName = entity.CreateByUserId.HasValue
                ? entity.User?.FullName ?? "User"
                : entity.CreateByAdmin?.FullName ?? "Admin",
            UserAvatar = entity.CreateByUserId.HasValue
                ? entity.User?.ProfilePicture ?? "/img/avatar.jpg"
                : entity.CreateByAdmin?.ProfilePicture ?? "/img/admin-avatar.jpg",
            Rating = entity.FeedbackRate,
            Comment = entity.FeedbackComment,
            CreatedAt = entity.CreateAt,
            EventName = entity.Event?.Name ?? "Unknown Event",
            IsAdminReply = entity.CreateByAdminId.HasValue,
            AdminName = entity.CreateByAdmin?.FullName,
            AdminReplyAt = entity.CreateByAdminId.HasValue ? entity.CreateAt : null
        };
    }
}