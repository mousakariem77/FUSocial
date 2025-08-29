using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class EventMemberService : IEventMemberService
{
    private readonly IEventMemberRepository _eventMemberRepository;
    private readonly ILogger<EventMemberService> _logger;

    public EventMemberService(IEventMemberRepository eventMemberRepository, ILogger<EventMemberService> logger)
    {
        _eventMemberRepository = eventMemberRepository;
        _logger = logger;
    }

    public async Task<EventMember> RegisterEventService(EventMember eventMember)
    {
        try
        {
            var result = await _eventMemberRepository.RegisterEventAsync(eventMember);
            _logger.LogInformation("User {UserId} registered for event {EventId}",
                result.UserId, result.EventId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while registering user for event");
            throw;
        }
    }

    public async Task<EventMember?> GetEventMemberService(long userId, long eventId)
    {
        try
        {
            return await _eventMemberRepository.GetEventMemberAsync(userId, eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting event member");
            throw;
        }
    }

    public async Task<List<EventMember>> GetEventMembersService(long eventId)
    {
        try
        {
            return await _eventMemberRepository.GetEventMembersAsync(eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting event members");
            throw;
        }
    }

    public async Task<List<EventMember>> GetUserEventsService(long userId)
    {
        try
        {
            return await _eventMemberRepository.GetUserEventsAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting user events");
            throw;
        }
    }

    public async Task<List<EventMember>> GetListEventMemberService()
    {
        try
        {
            _logger.LogInformation("Fetching list of group members");

            var members = await _eventMemberRepository.GetListMemberAsync();

            if (members.Count == 0) _logger.LogWarning("No members found");

            return members;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching event members");
            throw;
        }
    }

    public async Task<EventMember> UpdateEventMemberStatusService(long eventMemberId, string status)
    {
        try
        {
            return await _eventMemberRepository.UpdateEventMemberStatusAsync(eventMemberId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating event member status");
            throw;
        }
    }

    public async Task DeleteEventMemberService(long eventMemberId)
    {
        try
        {
            await _eventMemberRepository.DeleteEventMemberAsync(eventMemberId);
            _logger.LogInformation("Event member {EventMemberId} deleted", eventMemberId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting event member");
            throw;
        }
    }

    public async Task<bool> IsUserRegisteredService(long userId, long eventId)
    {
        try
        {
            return await _eventMemberRepository.IsUserRegisteredAsync(userId, eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while checking registration status");
            throw;
        }
    }
}