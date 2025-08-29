using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Repository.Repository;

public class NotificationRepository : INotificationRepository
{
    private readonly FusContext _context;

    public NotificationRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<List<Notification>> GetNotificationsByUserIdsAsync(int userId)
    {
        try
        {
            if (_context == null) throw new Exception("Database context is null");

            return await _context.Notifications
                .Where(n => n.UserId == userId && (n.IsDeleted == null || n.IsDeleted == false))
                .OrderByDescending(n => n.CreatedAt)
                .Take(20)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving notifications by user ID: {ex.Message}");
            return new List<Notification>();
        }
    }

    public async Task<Notification?> GetNotificationByIdAsync(int notificationId)
    {
        try
        {
            var notification = await _context.Notifications
                .Include(n => n.User)
                .FirstOrDefaultAsync(n => n.NotificationId == notificationId &&
                                          (n.IsDeleted == null || n.IsDeleted == false));

            if (notification == null)
                throw new Exception("Notification not found.");

            return notification;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving notification: {ex.Message}");
            return null;
        }
    }

    public async Task<Notification?> AddNotificationAsync(Notification? notification)
    {
        try
        {
            if (notification == null) return null;

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            return notification;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating notification: {ex.Message}");
            return null;
        }
    }

    public async Task<Notification?> UpdateNotificationAsync(Notification notification)
    {
        try
        {
            if (notification == null) return null;

            var existingNotification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == notification.NotificationId);

            if (existingNotification == null) return null;

            // Update properties
            existingNotification.IsRead = notification.IsRead;
            existingNotification.UpdatedAt = notification.UpdatedAt;
            existingNotification.UpdatedBy = notification.UpdatedBy;

            _context.Notifications.Update(existingNotification);
            await _context.SaveChangesAsync();

            return existingNotification;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating notification: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> MarkAllAsReadAsync(int userId)
    {
        try
        {
            var unreadNotifications = await _context.Notifications
                .Where(n => n.UserId == userId &&
                            (n.IsRead == null || n.IsRead == false) &&
                            (n.IsDeleted == null || n.IsDeleted == false))
                .ToListAsync();

            if (!unreadNotifications.Any()) return true;

            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
                notification.UpdatedAt = DateTime.UtcNow;
            }

            _context.Notifications.UpdateRange(unreadNotifications);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error marking all notifications as read: {ex.Message}");
            return false;
        }
    }

    public async Task<int> GetUnreadCountAsync(int userId)
    {
        try
        {
            return await _context.Notifications
                .Where(n => n.UserId == userId &&
                            (n.IsRead == null || n.IsRead == false) &&
                            (n.IsDeleted == null || n.IsDeleted == false))
                .CountAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting unread count: {ex.Message}");
            return 0;
        }
    }

    public async Task<bool> HasRecentSimilarNotificationAsync(int userId, string type, long? referenceId,
        TimeSpan timeWindow)
    {
        try
        {
            var cutoffTime = DateTime.UtcNow.Subtract(timeWindow);

            return await _context.Notifications
                .AnyAsync(n => n.UserId == userId &&
                               n.Type == type &&
                               n.ReferenceId == referenceId &&
                               n.CreatedAt >= cutoffTime &&
                               (n.IsDeleted == null || n.IsDeleted == false));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error checking for similar notifications: {ex.Message}");
            return false;
        }
    }


    public async Task DeleteNotificationAsync(int id)
    {
        try
        {
            var notification = await _context.Notifications.FindAsync((long)id);

            if (notification == null) return;

            notification.IsDeleted = true;
            notification.UpdatedAt = DateTime.UtcNow;
            notification.DeletedBy = notification.UserId;

            _context.Notifications.Update(notification);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Ghi lại lỗi nếu có
            Console.WriteLine($"Error deleting notification: {ex.Message}");
        }
    }
}