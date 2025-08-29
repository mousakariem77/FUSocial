using Models;

namespace Services.IService;

public interface IEventService
{
    Task<Event> CreateEventService(Event eventObj);
    Task<Event> GetEventByIdService(long eventId);
    Task<List<Event>> GetAllEventsService();
    Task<List<Event>> GetAllEventsForUserService();
    Task<Event> UpdateEventService(Event eventObj);
    Task DeleteEventService(long eventId);
    Task<List<Event>> GetEventsWithPaginationService(int offset, int limit);
    Task<int> GetTotalEventsCountService();
    Task<Event> ApproveEventService(long eventId);
    Task<Event> RejectEventService(long eventId);
    Task<List<Event>> GetEventsWithPaginationByStatusService(string status, int offset, int limit);
    Task<int> GetTotalEventsCountByStatusService(string status);

    Task<List<Event>> SearchEventsService(
    string? titleKeyword,
    string? eventType,
    string? location,
    bool? isActive = null,
    string? status = null,
    bool? isDeleted = false);
}