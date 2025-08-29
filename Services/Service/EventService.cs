using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;
    private readonly ILogger<EventService> _logger;
    private readonly ISmtpService _smtpService;
    private readonly IUserService _userService;

    public EventService(IEventRepository eventRepository, ILogger<EventService> logger, ISmtpService smtpService,
        IUserService userService)
    {
        _eventRepository = eventRepository;
        _logger = logger;
        _smtpService = smtpService;
        _userService = userService;
    }

    public async Task<Event> CreateEventService(Event eventObj)
    {
        try
        {
            var result = await _eventRepository.CreateEventAsync(eventObj);
            _logger.LogInformation("Created event with ID {EventId}", result.EventId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating event");
            throw;
        }
    }

    public async Task<Event> GetEventByIdService(long eventId)
    {
        try
        {
            var result = await _eventRepository.GetEventByIdAsync(eventId);
            _logger.LogInformation("Retrieved event with ID {EventId}", eventId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<Event>> GetAllEventsService()
    {
        try
        {
            var result = await _eventRepository.GetAllEventsAsync();
            _logger.LogInformation("Retrieved all events");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving all events");
            throw;
        }
    }

    public async Task<Event> UpdateEventService(Event eventObj)
    {
        try
        {
            var result = await _eventRepository.UpdateEventAsync(eventObj);
            _logger.LogInformation("Updated event with ID {EventId}", result.EventId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating event with ID {EventId}", eventObj.EventId);
            throw;
        }
    }

    public async Task DeleteEventService(long eventId)
    {
        try
        {
            await _eventRepository.DeleteEventAsync(eventId);
            _logger.LogInformation("Deleted event with ID {EventId}", eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<Event>> GetAllEventsForUserService()
    {
        try
        {
            var result = await _eventRepository.GetAllEventsForUserAsync();
            _logger.LogInformation("Retrieved all approved events for users");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving approved events for users");
            throw;
        }
    }

    public async Task<Event> ApproveEventService(long eventId)
    {
        try
        {
            var eventToApprove = await _eventRepository.GetEventByIdAsync(eventId);
            var userOwner = await _userService.GetUserByIdService(eventToApprove.UserId.Value);

            var result = await _eventRepository.ApproveEventAsync(eventId);

            // Gửi email thông báo cho user
            await SendEventApprovalEmail(userOwner, eventToApprove);

            _logger.LogInformation("Approved event with ID {EventId} and sent notification email", eventId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while approving event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<Event> RejectEventService(long eventId)
    {
        try
        {
            var result = await _eventRepository.RejectEventAsync(eventId);
            _logger.LogInformation("Rejected event with ID {EventId}", eventId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while rejecting event with ID {EventId}", eventId);
            throw;
        }
    }


    public async Task<List<Event>> GetEventsWithPaginationService(int offset, int limit)
    {
        try
        {
            var events = await _eventRepository.GetEventsWithPaginationAsync(offset, limit);
            return events;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating event list! {e.Message}");
        }
    }

    public async Task<int> GetTotalEventsCountService()
    {
        try
        {
            var totalCount = await _eventRepository.GetTotalEventsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total events! {e.Message}");
        }
    }

    public async Task<List<Event>> GetEventsWithPaginationByStatusService(string status, int offset, int limit)
    {
        try
        {
            var events = await _eventRepository.GetEventsWithPaginationByStatusAsync(status, offset, limit);
            return events;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating event list by status '{status}'! {e.Message}");
        }
    }

    public async Task<int> GetTotalEventsCountByStatusService(string status)
    {
        try
        {
            return await _eventRepository.GetTotalEventsCountByStatusAsync(status);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting events by status '{status}': {e.Message}");
        }
    }

    private async Task SendEventApprovalEmail(User user, Event eventInfo)
    {
        try
        {
            var subject = "Event Approved / Sự kiện đã được phê duyệt";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #4CAF50; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .event-details {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #4CAF50; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                    .success {{ color: #4CAF50; font-weight: bold; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>🎉 Event Approved</h1>
                        <h2>🎉 Sự kiện đã được phê duyệt</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Dear {user.FullName ?? user.Email},</h3>
                        <p>Congratulations! Your event has been <span class=""success"">approved</span> by our admin team.</p>
                        
                        <h3>Kính chào {user.FullName ?? user.Email},</h3>
                        <p>Chúc mừng! Sự kiện của bạn đã được <span class=""success"">phê duyệt</span> bởi đội ngũ quản trị.</p>
                        
                        <div class=""event-details"">
                            <h4>📅 Event Details / Chi tiết sự kiện:</h4>
                            <p><strong>Name / Tên:</strong> {eventInfo.Name}</p>
                            <p><strong>Date / Ngày:</strong> {eventInfo.StartDate:dd/MM/yyyy HH:mm}</p>
                            <p><strong>Location / Địa điểm:</strong> {eventInfo.Location ?? "TBA"}</p>
                            {(string.IsNullOrEmpty(eventInfo.Description) ? "" : $"<p><strong>Description / Mô tả:</strong> {eventInfo.Description}</p>")}
                        </div>
                        
                        <p>Your event is now live and visible to all users!</p>
                        <p>Sự kiện của bạn đã được kích hoạt và hiển thị cho tất cả người dùng!</p>
                        
                        <p>Thank you for organizing events with us.<br>
                        Cảm ơn bạn đã tổ chức sự kiện cùng chúng tôi.</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Admin Team / Đội ngũ Quản trị</p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailAsync(user.Email, subject, body);

            _logger.LogInformation("Event approval email sent to user {UserId}", user.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send event approval email to user {UserId}", user.UserId);
            // Không throw exception để không ảnh hưởng đến việc approve event
        }
    }

    public async Task<List<Event>> SearchEventsService(
    string? titleKeyword,
    string? eventType,
    string? location,
    bool? isActive = null,
    string? status = null,
    bool? isDeleted = false)
    {
        try
        {
            var result = await _eventRepository.SearchEventsAsync(
                titleKeyword,
                eventType,
                location,
                isActive,
                status,
                isDeleted
            );

            _logger.LogInformation("SearchEventsService retrieved {Count} events", result.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching events");
            throw;
        }
    }

}