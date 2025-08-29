using Models;

namespace Services.IService;

public interface IGroupMemberService
{
    Task<List<GroupMember>> GetListGroupMemberByGroupIdService(long groupId);
    //Task<List<GroupMember>> GetAllEventMembersService();


    Task DeleteGroupMemberService(long groupId, long userId);
    Task<GroupMember> GetGroupMemberByIdService(long groupId);

    Task ChangeRoleService(int groupId, int userId, bool isAdmin);
    Task<List<GroupMember>> GetListGroupMemberService();
    Task<GroupMember?> GetGroupMemberByUserAndGroupAsync(long userId, long groupId);

    Task<GroupMember> CreateGroupMemberService(long groupId, long userId, string status);
    Task<List<GroupMember>> GetApprovedMembersService(long groupId);
    Task<List<GroupMember>> GetPendingRequestsService(long groupId);
    Task<bool> ApproveJoinRequestService(long groupId, long userId);
    Task<bool> RejectJoinRequestService(long groupId, long userId);
}