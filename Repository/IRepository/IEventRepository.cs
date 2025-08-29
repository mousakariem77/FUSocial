using Models;

namespace Repository.IRepository;

public interface IEventRepository
{
    Task<Event> CreateEventAsync(Event eventObj);
    Task<Event> GetEventByIdAsync(long eventId);
    Task<List<Event>> GetAllEventsAsync();
    Task<List<Event>> GetAllEventsForUserAsync();
    Task<Event> UpdateEventAsync(Event eventObj);
    Task DeleteEventAsync(long eventId);
    Task<List<Event>> GetEventsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalEventsCountAsync();
    Task<Event> ApproveEventAsync(long eventId);
    Task<Event> RejectEventAsync(long eventId);
    Task<List<Event>> GetEventsWithPaginationByStatusAsync(string status, int offset, int limit);
    Task<int> GetTotalEventsCountByStatusAsync(string status);

    Task<List<Event>> SearchEventsAsync(
    string? titleKeyword,
    string? eventType,
    string? location,
    bool? isActive = null,
    string? status = null,
    bool? isDeleted = false);
}