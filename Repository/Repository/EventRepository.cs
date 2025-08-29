using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class EventRepository : IEventRepository
{
    private readonly FusContext _context;
    private readonly ILogger<EventRepository> _logger;

    public EventRepository(FusContext context, ILogger<EventRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Event> GetEventByIdAsync(long eventId)
    {
        try
        {
            var eventObj = await _context.Events
                .Include(e => e.User) // Include User information
                .Include(e => e.CreateByAdmin) // Include Admin information
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventObj == null)
            {
                _logger.LogWarning("Event with ID {EventId} not found", eventId);
                throw new KeyNotFoundException($"Event with ID {eventId} not found.");
            }

            return eventObj;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<Event>> GetAllEventsAsync()
    {
        try
        {
            var events = await _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin) // Include Admin creator
                .Where(e => !e.IsDelete)
                .OrderByDescending(e => e.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} events with creator information", events.Count);

            foreach (var evt in events.Take(3))
            {
                var creatorName = evt.User?.FullName ?? evt.CreateByAdmin?.FullName ?? "Unknown";
                var creatorType = evt.CreateByAdminId.HasValue ? "Admin" : "User";
                _logger.LogInformation("Event {EventId}: Creator = {CreatorName} (Type: {CreatorType})",
                    evt.EventId, creatorName, creatorType);
            }

            return events;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all events");
            throw;
        }
    }


    public async Task<List<Event>> GetAllEventsForUserAsync()
    {
        try
        {
            var events = await _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin)
                .Where(e => !e.IsDelete 
                            && e.Status == "Approved"
                            && (
                                // Events được tạo bởi User (User không bị xóa)
                                (e.UserId != null && e.User != null && (e.User.IsDeleted != true))
                                || 
                                // Events được tạo bởi Admin (Admin đang active)
                                (e.CreateByAdminId != null && e.CreateByAdmin != null && e.CreateByAdmin.IsActive == true)
                            ))
                .OrderByDescending(e => e.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} approved events for users", events.Count);

            return events;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all events for users");
            throw;
        }
    }

    public async Task<Event> UpdateEventAsync(Event eventObj)
    {
        if (eventObj == null) throw new ArgumentNullException(nameof(eventObj));

        try
        {
            var existingEvent = await _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin)
                .FirstOrDefaultAsync(e => e.EventId == eventObj.EventId);

            if (existingEvent == null)
            {
                _logger.LogWarning("Event with ID {EventId} not found for update", eventObj.EventId);
                throw new KeyNotFoundException($"Event with ID {eventObj.EventId} not found.");
            }

            // Update fields
            existingEvent.Name = eventObj.Name;
            existingEvent.Type = eventObj.Type;
            existingEvent.Description = eventObj.Description;
            existingEvent.Location = eventObj.Location;
            existingEvent.StartDate = eventObj.StartDate;
            existingEvent.EndDate = eventObj.EndDate;
            existingEvent.UpdateBy = eventObj.UpdateBy;
            existingEvent.UpdateByAdminId = eventObj.UpdateByAdminId; // Support admin updates
            existingEvent.UpdateAt = DateTime.Now;
            existingEvent.IsActive = eventObj.IsActive;
            existingEvent.IsDelete = eventObj.IsDelete;
            existingEvent.Status = eventObj.Status;

            _context.Events.Update(existingEvent);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Event with ID {EventId} updated successfully", eventObj.EventId);

            return existingEvent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating event with ID {EventId}", eventObj.EventId);
            throw;
        }
    }

    public async Task DeleteEventAsync(long eventId)
    {
        try
        {
            var eventObj = await _context.Events.FindAsync(eventId);
            if (eventObj == null)
            {
                _logger.LogWarning("Event with ID {EventId} not found for deletion", eventId);
                throw new KeyNotFoundException($"Event with ID {eventId} not found.");
            }

            eventObj.IsDelete = true;
            eventObj.DeleteAt = DateTime.Now;
            // Note: DeleteByAdminId should be set by the calling service if needed

            _context.Events.Update(eventObj);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Event with ID {EventId} marked as deleted", eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<Event> CreateEventAsync(Event eventObj)
    {
        if (eventObj == null) throw new ArgumentNullException(nameof(eventObj));

        try
        {
            eventObj.CreateAt = DateTime.Now;
            eventObj.UpdateAt = DateTime.Now;
            eventObj.IsDelete = false;

            await _context.Events.AddAsync(eventObj);
            await _context.SaveChangesAsync();

            var createdEvent = await _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin)
                .FirstOrDefaultAsync(e => e.EventId == eventObj.EventId);

            if (createdEvent == null)
            {
                _logger.LogWarning("Created event not found after save: {EventId}", eventObj.EventId);
                return eventObj;
            }

            var creatorName = createdEvent.User?.FullName ?? createdEvent.CreateByAdmin?.FullName ?? "Unknown";
            var creatorType = createdEvent.CreateByAdminId.HasValue ? "Admin" : "User";

            _logger.LogInformation(
                "Event created successfully with ID {EventId}, Status: {Status}, Creator: {CreatorName} ({CreatorType})",
                createdEvent.EventId, createdEvent.Status, creatorName, creatorType);

            return createdEvent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating event");
            throw;
        }
    }

    public async Task<Event> ApproveEventAsync(long eventId)
    {
        try
        {
            var eventObj = await _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventObj == null) throw new KeyNotFoundException($"Event with ID {eventId} not found.");

            eventObj.Status = "Approved";
            eventObj.IsActive = true;
            eventObj.UpdateAt = DateTime.Now;

            _context.Events.Update(eventObj);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Event with ID {EventId} approved", eventId);
            return eventObj;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while approving event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<Event> RejectEventAsync(long eventId)
    {
        try
        {
            var eventObj = await _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventObj == null) throw new KeyNotFoundException($"Event with ID {eventId} not found.");

            eventObj.Status = "Rejected";
            eventObj.IsActive = false;
            eventObj.UpdateAt = DateTime.Now;

            _context.Events.Update(eventObj);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Event with ID {EventId} rejected", eventId);
            return eventObj;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while rejecting event with ID {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<Event>> GetEventsWithPaginationAsync(int offset, int limit)
    {
        return await _context.Events
            .Include(e => e.User)
            .Include(e => e.CreateByAdmin)
            .Where(e => !e.IsDelete)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalEventsCountAsync()
    {
        return await _context.Events
            .Where(e => !e.IsDelete)
            .CountAsync();
    }

    public async Task<List<Event>> GetEventsWithPaginationByStatusAsync(string status, int offset, int limit)
    {
        return await _context.Events
            .Include(e => e.User)
            .Include(e => e.CreateByAdmin)
            .Where(e => e.Status == status)
            .OrderByDescending(e => e.CreateAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalEventsCountByStatusAsync(string status)
    {
        return await _context.Events.CountAsync(e => e.Status == status);
    }

    public async Task<List<Event>> SearchEventsAsync(
    string? titleKeyword,
    string? eventType,
    string? location,
    bool? isActive = null,
    string? status = null,
    bool? isDeleted = false)
    {
        try
        {
            var query = _context.Events
                .Include(e => e.User)
                .Include(e => e.CreateByAdmin)
                .AsQueryable();

            // Search by Title (case-insensitive)
            if (!string.IsNullOrWhiteSpace(titleKeyword))
            {
                var loweredKeyword = titleKeyword.ToLower();
                query = query.Where(e => EF.Functions.Collate(e.Name, "Vietnamese_CI_AI")
                          .Contains(titleKeyword));

            }

            // Filter by Event Type
            if (!string.IsNullOrWhiteSpace(eventType))
            {
                var loweredType = eventType.ToLower();
                query = query.Where(e => e.Type != null &&
                                         e.Type.ToLower() == loweredType);
            }

            // Filter by Location (Campus)
            if (!string.IsNullOrWhiteSpace(location))
            {
                var loweredLocation = location.ToLower();
                query = query.Where(e => e.Location != null &&
                                         EF.Functions.Like(e.Location.ToLower(), $"%{loweredLocation}%"));
            }

            // Filter by Status
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(e => e.Status == status);

            // Filter by IsActive
            if (isActive.HasValue)
                query = query.Where(e => e.IsActive == isActive);

            // Filter by IsDeleted
            if (isDeleted.HasValue)
                query = query.Where(e => e.IsDelete == isDeleted.Value);

            var result = await query
                .OrderByDescending(e => e.CreateAt)
                .ToListAsync();

            _logger.LogInformation("SearchEventsAsync found {Count} events", result.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while searching events");
            throw;
        }
    }

}