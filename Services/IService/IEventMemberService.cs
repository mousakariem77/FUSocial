using Models;

namespace Services.IService;

public interface IEventMemberService
{
    Task<EventMember> RegisterEventService(EventMember eventMember);
    Task<EventMember?> GetEventMemberService(long userId, long eventId);
    Task<List<EventMember>> GetEventMembersService(long eventId);
    Task<List<EventMember>> GetUserEventsService(long userId);
    Task<EventMember> UpdateEventMemberStatusService(long eventMemberId, string status);
    Task DeleteEventMemberService(long eventMemberId);
    Task<bool> IsUserRegisteredService(long userId, long eventId);
    Task<List<EventMember>> GetListEventMemberService();
}