using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class FeedbackService : IFeedbackService
{
    private readonly IFeedbackRepository _feedbackRepository;
    private readonly ILogger<FeedbackService> _logger;

    public FeedbackService(IFeedbackRepository feedbackRepository, ILogger<FeedbackService> logger)
    {
        _feedbackRepository = feedbackRepository;
        _logger = logger;
    }

    public async Task<Feedback> CreateFeedbackService(Feedback feedback)
    {
        try
        {
            // Check if user already gave feedback for this event (only for user feedback, not admin replies)
            if (feedback.CreateByUserId.HasValue)
            {
                var existingFeedback =
                    await _feedbackRepository.GetFeedbackByUserAndEventAsync(feedback.UserId.Value, feedback.EventId);
                if (existingFeedback != null)
                    throw new InvalidOperationException(
                        "You have already provided feedback for this event. You can only give feedback once per event.");
            }

            var result = await _feedbackRepository.CreateFeedbackAsync(feedback);
            _logger.LogInformation("Feedback created successfully for event {EventId} by {CreatorType} {CreatorId}",
                feedback.EventId,
                feedback.CreateByUserId.HasValue ? "user" : "admin",
                feedback.CreateByUserId ?? feedback.CreateByAdminId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating feedback");
            throw;
        }
    }

    public async Task<List<Feedback>> GetFeedbacksByEventService(long eventId)
    {
        try
        {
            return await _feedbackRepository.GetFeedbacksByEventAsync(eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting feedbacks for event {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<Feedback>> GetAllFeedbacksService()
    {
        try
        {
            return await _feedbackRepository.GetAllFeedbacksAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting all feedbacks");
            throw;
        }
    }

    public async Task<Feedback> GetFeedbackByIdService(long feedbackId)
    {
        try
        {
            return await _feedbackRepository.GetFeedbackByIdAsync(feedbackId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting feedback with ID {FeedbackId}", feedbackId);
            throw;
        }
    }

    public async Task<List<Feedback>> GetFeedbacksByUserService(long userId)
    {
        try
        {
            return await _feedbackRepository.GetFeedbacksByUserAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting feedbacks for user {UserId}", userId);
            throw;
        }
    }

    public async Task DeleteFeedbackService(long feedbackId, long adminId)
    {
        try
        {
            await _feedbackRepository.DeleteFeedbackAsync(feedbackId, adminId);
            _logger.LogInformation("Feedback with ID {FeedbackId} deleted by admin {AdminId}", feedbackId, adminId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting feedback with ID {FeedbackId}", feedbackId);
            throw;
        }
    }

    public async Task<int> GetAverageRatingForEventService(long eventId)
    {
        try
        {
            return await _feedbackRepository.GetAverageRatingForEventAsync(eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting average rating for event {EventId}", eventId);
            throw;
        }
    }

    public async Task<bool> HasUserProvidedFeedbackService(long userId, long eventId)
    {
        try
        {
            var feedback = await _feedbackRepository.GetFeedbackByUserAndEventAsync(userId, eventId);
            return feedback != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while checking if user {UserId} provided feedback for event {EventId}", userId,
                eventId);
            throw;
        }
    }

    public async Task<Dictionary<int, int>> GetRatingDistributionForEventService(long eventId)
    {
        try
        {
            return await _feedbackRepository.GetRatingDistributionForEventAsync(eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting rating distribution for event {EventId}", eventId);
            throw;
        }
    }
}