using Models;

namespace Repository.IRepository;

public interface IEventMemberRepository
{
    Task<EventMember> RegisterEventAsync(EventMember eventMember);
    Task<EventMember?> GetEventMemberAsync(long userId, long eventId);
    Task<List<EventMember>> GetEventMembersAsync(long eventId);
    Task<List<EventMember>> GetUserEventsAsync(long userId);
    Task<EventMember> UpdateEventMemberStatusAsync(long eventMemberId, string status);
    Task DeleteEventMemberAsync(long eventMemberId);
    Task<bool> IsUserRegisteredAsync(long userId, long eventId);
    Task<List<EventMember>> GetListMemberAsync();
}