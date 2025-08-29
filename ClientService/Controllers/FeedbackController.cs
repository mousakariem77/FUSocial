using ClientService.DTO;
using ClientService.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Controllers;

public class FeedbackController : Controller
{
    private readonly ApiResponse _apiResponse;
    private readonly ILogger<FeedbackController> _logger;
    private readonly TokenHelper _tokenHelper;

    public FeedbackController(ApiResponse apiResponse, TokenHelper tokenHelper, ILogger<FeedbackController> logger)
    {
        _apiResponse = apiResponse;
        _tokenHelper = tokenHelper;
        _logger = logger;
    }

    private int? GetUserId()
    {
        try
        {
            var token = Request.Cookies["AuthToken"];
            if (string.IsNullOrEmpty(token)) return null;
            return _tokenHelper.GetIdFromToken(token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting UserId from token");
            return null;
        }
    }

    // User submits feedback for an event
    [HttpPost]
    public async Task<IActionResult> SubmitFeedback([FromBody] CreateFeedbackDTO feedbackDto)
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
                return Json(new { success = false, message = "You must be logged in to submit feedback" });

            var response = await _apiResponse.PostTAsync<CreateFeedbackDTO, FeedbackDTO>("api/Feedback", feedbackDto);

            if (response?.IsSuccess == true)
                return Json(
                    new { success = true, message = "Feedback submitted successfully!", data = response.Result });

            return Json(new { success = false, message = response?.Message ?? "Failed to submit feedback" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting feedback for event {EventId}", feedbackDto.EventId);
            return Json(new { success = false, message = "An error occurred while submitting feedback" });
        }
    }

    // Get feedback for a specific event
    [HttpGet]
    public async Task<IActionResult> GetEventFeedbacks(long eventId)
    {
        try
        {
            var response = await _apiResponse.GetTAsync<FeedbackListResponse>($"api/Feedback/event/{eventId}");

            if (response?.IsSuccess == true) return Json(new { success = true, data = response.Result });

            return Json(new { success = false, message = response?.Message ?? "Failed to load feedbacks" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting feedbacks for event {EventId}", eventId);
            return Json(new { success = false, message = "An error occurred while loading feedbacks" });
        }
    }

    // Check if user already provided feedback for an event
    [HttpGet]
    public async Task<IActionResult> CheckUserFeedback(long eventId)
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
                return Json(new { success = false, hasProvidedFeedback = false, message = "User not authenticated" });

            var response = await _apiResponse.GetTAsync<bool>($"api/Feedback/user/check/{eventId}");

            if (response?.IsSuccess == true) return Json(new { success = true, hasProvidedFeedback = response.Result });

            return Json(new
            {
                success = false, hasProvidedFeedback = false,
                message = response?.Message ?? "Failed to check feedback status"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking user feedback for event {EventId}", eventId);
            return Json(new
            {
                success = false, hasProvidedFeedback = false,
                message = "An error occurred while checking feedback status"
            });
        }
    }

    // Admin posts reply to feedback
    [HttpPost]
    public async Task<IActionResult> AdminReply([FromBody] AdminReplyRequest request)
    {
        try
        {
            var adminId = GetUserId();
            if (!adminId.HasValue) return Json(new { success = false, message = "Admin not authenticated" });

            var adminReplyDto = new AdminReplyDTO
            {
                EventId = request.EventId,
                ReplyComment = request.ReplyComment,
                ReplyToUserId = request.ReplyToUserId
            };

            var response =
                await _apiResponse.PostTAsync<AdminReplyDTO, FeedbackDTO>("api/Feedback/admin/reply", adminReplyDto);

            if (response?.IsSuccess == true)
                return Json(new { success = true, message = "Reply posted successfully!", data = response.Result });

            return Json(new { success = false, message = response?.Message ?? "Failed to post reply" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting admin reply for event {EventId}", request.EventId);
            return Json(new { success = false, message = "An error occurred while posting the reply" });
        }
    }

    // Admin deletes feedback
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFeedback(long feedbackId)
    {
        try
        {
            var response = await _apiResponse.DeleteTAsync<string>($"api/Feedback/{feedbackId}");

            if (response?.IsSuccess == true)
            {
                TempData["Success"] = "true";
                TempData["SuccessMessage"] = "Feedback deleted successfully.";
            }
            else
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = response?.Message ?? "Failed to delete feedback.";
            }

            // Redirect back to the previous page
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer) && Url.IsLocalUrl(referer)) return Redirect(referer);

            return RedirectToAction("IndexAdmin", "Event");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting feedback {FeedbackId}", feedbackId);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while deleting the feedback.";
            return RedirectToAction("IndexAdmin", "Event");
        }
    }

    // User views their own feedbacks
    public async Task<IActionResult> MyFeedbacks()
    {
        try
        {
            var userId = GetUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "true";
                TempData["ErrorMessage"] = "You must be logged in to view your feedbacks.";
                return RedirectToAction("Login", "Auth");
            }

            var response = await _apiResponse.GetTAsync<List<FeedbackDTO>>($"api/Feedback/user/{userId}");

            if (response?.IsSuccess == true) return View(response.Result ?? new List<FeedbackDTO>());

            _logger.LogWarning("Failed to fetch user feedbacks: {Message}", response?.Message);
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "Unable to load your feedbacks.";
            return View(new List<FeedbackDTO>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while fetching user feedbacks");
            TempData["Error"] = "true";
            TempData["ErrorMessage"] = "An error occurred while loading your feedbacks.";
            return View(new List<FeedbackDTO>());
        }
    }
}