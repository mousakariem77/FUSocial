using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class EventMemberRepository : IEventMemberRepository
{
    private readonly FusContext _context;
    private readonly ILogger<EventMemberRepository> _logger;

    public EventMemberRepository(FusContext context, ILogger<EventMemberRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<EventMember> RegisterEventAsync(EventMember eventMember)
    {
        if (eventMember == null) throw new ArgumentNullException(nameof(eventMember));

        try
        {
            // Check if user/admin already registered
            var existing = await _context.EventMembers
                .FirstOrDefaultAsync(em =>
                    ((em.UserId == eventMember.UserId && eventMember.UserId.HasValue) ||
                     (em.AdminId == eventMember.AdminId && eventMember.AdminId.HasValue)) &&
                    em.EventId == eventMember.EventId &&
                    !em.IsDelete);

            if (existing != null)
                throw new InvalidOperationException("User/Admin is already registered for this event");

            eventMember.CreateAt = DateTime.Now;
            eventMember.UpdateAt = DateTime.Now;
            eventMember.IsDelete = false;
            eventMember.Status = "Confirmed"; // Auto confirm registration

            // Set MemberType based on who is registering
            if (eventMember.AdminId.HasValue)
            {
                eventMember.MemberType = "Admin";
                eventMember.UserId = null; // Ensure only one is set
            }
            else if (eventMember.UserId.HasValue)
            {
                eventMember.MemberType = "User";
                eventMember.AdminId = null; // Ensure only one is set
            }
            else
            {
                throw new ArgumentException("Either UserId or AdminId must be provided");
            }

            await _context.EventMembers.AddAsync(eventMember);
            await _context.SaveChangesAsync();

            // Load with navigation properties
            var result = await _context.EventMembers
                .Include(em => em.User)
                .Include(em => em.Admin)
                .Include(em => em.Event)
                .FirstOrDefaultAsync(em => em.EventMemberId == eventMember.EventMemberId);

            var memberInfo = eventMember.MemberType == "Admin"
                ? $"Admin {eventMember.AdminId}"
                : $"User {eventMember.UserId}";

            _logger.LogInformation("{MemberInfo} registered for event {EventId} with role {Role}",
                memberInfo, eventMember.EventId, eventMember.Role);

            return result ?? eventMember;
        }
        catch (Exception ex)
        {
            var memberInfo = eventMember.MemberType == "Admin"
                ? $"Admin {eventMember.AdminId}"
                : $"User {eventMember.UserId}";

            _logger.LogError(ex, "Error occurred while registering {MemberInfo} for event {EventId}",
                memberInfo, eventMember.EventId);
            throw;
        }
    }

    // Overload for backward compatibility (User only)
    public async Task<EventMember?> GetEventMemberAsync(long userId, long eventId)
    {
        return await GetEventMemberAsync(userId, null, eventId);
    }

    public async Task<List<EventMember>> GetEventMembersAsync(long eventId)
    {
        try
        {
            return await _context.EventMembers
                .Include(em => em.User)
                .Include(em => em.Admin)
                .Where(em => em.EventId == eventId && !em.IsDelete)
                .OrderBy(em => em.CreateAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting members for event {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<EventMember>> GetListMemberAsync()
    {
        var list = new List<EventMember>();
        try
        {
            list = await _context.EventMembers.ToListAsync();

            if (list.Count <= 0)
                return new List<EventMember>();

            return list;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving group members.");
            throw new Exception("An error occurred while retrieving group members.", e);
        }
    }

    public async Task<List<EventMember>> GetUserEventsAsync(long userId)
    {
        try
        {
            return await _context.EventMembers
                .Include(em => em.Event)
                .ThenInclude(e => e.User) // Include event creator (User)
                .Include(em => em.Event)
                .ThenInclude(e => e.CreateByAdmin) // Include event creator (Admin)
                .Include(em => em.User)
                .Where(em => em.UserId == userId && !em.IsDelete)
                .OrderByDescending(em => em.CreateAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting events for user {UserId}", userId);
            throw;
        }
    }

    public async Task<EventMember> UpdateEventMemberStatusAsync(long eventMemberId, string status)
    {
        try
        {
            var eventMember = await _context.EventMembers
                .Include(em => em.User)
                .Include(em => em.Admin)
                .Include(em => em.Event)
                .FirstOrDefaultAsync(em => em.EventMemberId == eventMemberId);

            if (eventMember == null)
                throw new KeyNotFoundException($"Event member with ID {eventMemberId} not found");

            eventMember.Status = status;
            eventMember.UpdateAt = DateTime.Now;

            _context.EventMembers.Update(eventMember);
            await _context.SaveChangesAsync();

            return eventMember;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating event member status");
            throw;
        }
    }

    public async Task DeleteEventMemberAsync(long eventMemberId)
    {
        try
        {
            var eventMember = await _context.EventMembers.FindAsync(eventMemberId);
            if (eventMember == null)
                throw new KeyNotFoundException($"Event member with ID {eventMemberId} not found");

            eventMember.IsDelete = true;
            eventMember.UpdateAt = DateTime.Now;

            _context.EventMembers.Update(eventMember);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Event member {EventMemberId} marked as deleted", eventMemberId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting event member {EventMemberId}", eventMemberId);
            throw;
        }
    }

    public async Task<bool> IsUserRegisteredAsync(long userId, long eventId)
    {
        try
        {
            return await _context.EventMembers
                .AnyAsync(em => em.UserId == userId &&
                                em.EventId == eventId &&
                                !em.IsDelete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking registration status");
            throw;
        }
    }

    public async Task<EventMember?> GetEventMemberAsync(long? userId, long? adminId, long eventId)
    {
        try
        {
            return await _context.EventMembers
                .Include(em => em.Event)
                .Include(em => em.User)
                .Include(em => em.Admin)
                .FirstOrDefaultAsync(em =>
                    ((em.UserId == userId && userId.HasValue) ||
                     (em.AdminId == adminId && adminId.HasValue)) &&
                    em.EventId == eventId &&
                    !em.IsDelete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting event member");
            throw;
        }
    }

    public async Task<List<EventMember>> GetAdminEventsAsync(long adminId)
    {
        try
        {
            return await _context.EventMembers
                .Include(em => em.Event)
                .ThenInclude(e => e.User) // Include event creator (User)
                .Include(em => em.Event)
                .ThenInclude(e => e.CreateByAdmin) // Include event creator (Admin)
                .Include(em => em.Admin)
                .Where(em => em.AdminId == adminId && !em.IsDelete)
                .OrderByDescending(em => em.CreateAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting events for admin {AdminId}", adminId);
            throw;
        }
    }

    public async Task<bool> IsAdminRegisteredAsync(long adminId, long eventId)
    {
        try
        {
            return await _context.EventMembers
                .AnyAsync(em => em.AdminId == adminId &&
                                em.EventId == eventId &&
                                !em.IsDelete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking admin registration status");
            throw;
        }
    }

    public async Task<EventMember> RegisterAdminForEventAsync(long adminId, long eventId, string role = "Organizer")
    {
        var eventMember = new EventMember
        {
            AdminId = adminId,
            EventId = eventId,
            Role = role,
            Status = "Confirmed",
            MemberType = "Admin",
            CreateAt = DateTime.UtcNow,
            UpdateAt = DateTime.UtcNow,
            IsDelete = false
        };

        return await RegisterEventAsync(eventMember);
    }
}