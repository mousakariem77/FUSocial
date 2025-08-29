using Models;

namespace Services.IService;

public interface IGroupService
{
    Task<List<Group>> GetAllGroupsService();
    Task<List<Group>> GetGroupsOfUserService(long userId);


    Task<Group> GetGroupByIdService(long groupId);

    Task<Group> CreateGroupService(Group group);

    Task<Group> UpdateGroupService(Group group);

    Task DeleteGroupService(long groupId);
    Task<List<(Group group, User creator)>> GetGroupsWithPaginationService(int offset, int limit);
    Task<int> GetTotalGroupsCountService();

    Task<List<(Group group, User creator)>> SearchGroupsService(
        string? keyword,
        bool? isActive = null,
        string? privacyLevel = null,
        bool? isDeleted = false,
        int page = 1,
        int limit = 10);
}