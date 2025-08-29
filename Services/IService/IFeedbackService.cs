using Models;

namespace Services.IService;

public interface IFeedbackService
{
    Task<Feedback> CreateFeedbackService(Feedback feedback);
    Task<List<Feedback>> GetFeedbacksByEventService(long eventId);
    Task<List<Feedback>> GetAllFeedbacksService();
    Task<Feedback> GetFeedbackByIdService(long feedbackId);
    Task<List<Feedback>> GetFeedbacksByUserService(long userId);
    Task DeleteFeedbackService(long feedbackId, long adminId);
    Task<int> GetAverageRatingForEventService(long eventId);
    Task<bool> HasUserProvidedFeedbackService(long userId, long eventId);
    Task<Dictionary<int, int>> GetRatingDistributionForEventService(long eventId);
}