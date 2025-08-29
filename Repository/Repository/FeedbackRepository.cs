using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class FeedbackRepository : IFeedbackRepository
{
    private readonly FusContext _context;
    private readonly ILogger<FeedbackRepository> _logger;

    public FeedbackRepository(FusContext context, ILogger<FeedbackRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Feedback> CreateFeedbackAsync(Feedback feedback)
    {
        if (feedback == null) throw new ArgumentNullException(nameof(feedback));

        try
        {
            feedback.CreateAt = DateTime.Now;
            feedback.UpdateAt = DateTime.Now;
            feedback.IsDelete = false;

            await _context.AddAsync(feedback);
            await _context.SaveChangesAsync();

            // Load navigation properties for return
            var createdFeedback = await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Event)
                .Include(f => f.CreateByAdmin)
                .FirstOrDefaultAsync(f => f.FeedbackId == feedback.FeedbackId);

            _logger.LogInformation("Feedback created successfully for event {EventId}", feedback.EventId);
            return createdFeedback ?? feedback;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating feedback");
            throw;
        }
    }

    public async Task<List<Feedback>> GetFeedbacksByEventAsync(long eventId)
    {
        try
        {
            return await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.CreateByAdmin)
                .Include(f => f.Event)
                .Where(f => f.EventId == eventId && !f.IsDelete)
                .OrderByDescending(f => f.CreateAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving feedbacks for event {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<Feedback>> GetAllFeedbacksAsync()
    {
        try
        {
            return await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Event)
                .Include(f => f.CreateByAdmin)
                .Where(f => !f.IsDelete)
                .OrderByDescending(f => f.CreateAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all feedbacks");
            throw;
        }
    }

    public async Task<Feedback> GetFeedbackByIdAsync(long feedbackId)
    {
        try
        {
            var feedback = await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Event)
                .Include(f => f.CreateByAdmin)
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId && !f.IsDelete);

            if (feedback == null)
            {
                _logger.LogWarning("Feedback with ID {FeedbackId} not found", feedbackId);
                throw new KeyNotFoundException($"Feedback with ID {feedbackId} not found.");
            }

            return feedback;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving feedback with ID {FeedbackId}", feedbackId);
            throw;
        }
    }

    public async Task<List<Feedback>> GetFeedbacksByUserAsync(long userId)
    {
        try
        {
            return await _context.Feedbacks
                .Include(f => f.Event)
                .Include(f => f.CreateByAdmin)
                .Where(f => f.CreateByUserId == userId && !f.IsDelete)
                .OrderByDescending(f => f.CreateAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving feedbacks for user {UserId}", userId);
            throw;
        }
    }

    public async Task<Feedback> GetFeedbackByUserAndEventAsync(long userId, long eventId)
    {
        try
        {
            return await _context.Feedbacks
                .Include(f => f.User)
                .Include(f => f.Event)
                .Include(f => f.CreateByAdmin)
                .FirstOrDefaultAsync(f => f.CreateByUserId == userId &&
                                          f.EventId == eventId &&
                                          !f.IsDelete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving feedback for user {UserId} and event {EventId}",
                userId, eventId);
            throw;
        }
    }

    public async Task DeleteFeedbackAsync(long feedbackId, long adminId)
    {
        try
        {
            var feedback = await _context.Feedbacks.FindAsync(feedbackId);
            if (feedback == null)
            {
                _logger.LogWarning("Feedback with ID {FeedbackId} not found for deletion", feedbackId);
                throw new KeyNotFoundException($"Feedback with ID {feedbackId} not found.");
            }

            feedback.IsDelete = true;
            feedback.DeleteByAdminId = adminId;
            feedback.DeleteAt = DateTime.Now;
            feedback.UpdateAt = DateTime.Now;

            _context.Feedbacks.Update(feedback);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Feedback with ID {FeedbackId} marked as deleted by admin {AdminId}",
                feedbackId, adminId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting feedback with ID {FeedbackId}", feedbackId);
            throw;
        }
    }

    public async Task<int> GetAverageRatingForEventAsync(long eventId)
    {
        try
        {
            var averageRating = await _context.Feedbacks
                .Where(f => f.EventId == eventId &&
                            !f.IsDelete &&
                            f.FeedbackRate.HasValue &&
                            f.CreateByUserId.HasValue) // Only count user ratings, not admin replies
                .AverageAsync(f => (double?)f.FeedbackRate) ?? 0;

            return (int)Math.Round(averageRating);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while calculating average rating for event {EventId}", eventId);
            throw;
        }
    }

    public async Task<Dictionary<int, int>> GetRatingDistributionForEventAsync(long eventId)
    {
        try
        {
            var ratings = await _context.Feedbacks
                .Where(f => f.EventId == eventId &&
                            !f.IsDelete &&
                            f.FeedbackRate.HasValue &&
                            f.CreateByUserId.HasValue) // Only count user ratings
                .GroupBy(f => f.FeedbackRate.Value)
                .Select(g => new { Rating = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Rating, x => x.Count);

            // Ensure all ratings from 1-5 are present
            var distribution = new Dictionary<int, int>();
            for (var i = 1; i <= 5; i++) distribution[i] = ratings.ContainsKey(i) ? ratings[i] : 0;

            return distribution;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting rating distribution for event {EventId}", eventId);
            throw;
        }
    }
}