using Models;

namespace Repository.IRepository;

public interface IFeedbackRepository
{
    Task<Feedback> CreateFeedbackAsync(Feedback feedback);
    Task<List<Feedback>> GetFeedbacksByEventAsync(long eventId);
    Task<List<Feedback>> GetAllFeedbacksAsync();
    Task<Feedback> GetFeedbackByIdAsync(long feedbackId);
    Task<List<Feedback>> GetFeedbacksByUserAsync(long userId);
    Task<Feedback> GetFeedbackByUserAndEventAsync(long userId, long eventId);
    Task DeleteFeedbackAsync(long feedbackId, long adminId);
    Task<int> GetAverageRatingForEventAsync(long eventId);
    Task<Dictionary<int, int>> GetRatingDistributionForEventAsync(long eventId);
}