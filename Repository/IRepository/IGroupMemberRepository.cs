using Models;

namespace Library.Repository.Interface;

public interface IGroupMemberRepository
{
    Task DeleteGroupAsync(int groupId, int userId);

    Task<List<GroupMember>> GetListMemberByGroupIdAsync(long groupId);

    Task ChangeRoleAsync(int groupId, int userId, bool isAdmin);
    Task<GroupMember> GetByIdAsync(long groupId);

    Task<List<GroupMember>> GetListMemberAsync();
    Task<GroupMember?> GetGroupMemberByUserAndGroupAsync(long userId, long groupId);
    Task<GroupMember> CreateNewGroupMemberAsync(long groupId, long userId, string status = "approved");
    Task<List<GroupMember>> GetApprovedMembersByGroupIdAsync(long groupId);
    Task<List<GroupMember>> GetPendingRequestsByGroupIdAsync(long groupId);
    Task<bool> ApproveJoinRequestAsync(long groupId, long userId);
    Task<bool> RejectJoinRequestAsync(long groupId, long userId);
    Task<bool> HasPendingRequestAsync(long groupId, long userId);
}