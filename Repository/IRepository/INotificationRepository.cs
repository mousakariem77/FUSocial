using Models;

namespace Library.Repository.Interface;

public interface INotificationRepository
{
    Task<List<Notification>> GetNotificationsByUserIdsAsync(int userId);
    Task<Notification?> GetNotificationByIdAsync(int notificationId);
    Task<Notification?> AddNotificationAsync(Notification? notification);
    Task<Notification?> UpdateNotificationAsync(Notification notification);
    Task<bool> MarkAllAsReadAsync(int userId);
    Task<int> GetUnreadCountAsync(int userId);
    Task<bool> HasRecentSimilarNotificationAsync(int userId, string type, long? referenceId, TimeSpan timeWindow);
    Task DeleteNotificationAsync(int id);
}