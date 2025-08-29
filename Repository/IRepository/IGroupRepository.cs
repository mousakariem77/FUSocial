using Models;

namespace Library.Repository.Interface;

public interface IGroupRepository
{
    Task<List<Group>> GetGroupsAsync();

    Task<Group> GetByIdAsync(long groupId);

    Task<List<Group>> GetGroupsOfUserAsync(long userId);

    Task<Group> UpdateGroupAsync(Group group);

    Task DeleteGroupAsync(long id);

    Task<Group> CreateGroupAsync(Group group);

    Task<List<Group>> listGroupsByUserIsAdminAsync(int userId);

    Task<List<Group>> listGroupsIsActiveAsync();

    Task<List<Group>> listGroupsUserNotJoinAsync(int userId);

    Task<List<Group>> GetGroupsUserJoinedAsMemberAsync(int userId);
    Task<List<(Group group, User creator)>> GetGroupsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalGroupsCountAsync();

    Task<List<(Group group, User creator)>> SearchGroupsAsync(
      string? keyword,
      bool? isActive = null,
      string? privacyLevel = null,
      bool? isDeleted = false,
      int offset = 0,
      int limit = 10);
}