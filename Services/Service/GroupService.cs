using Library.Repository.Interface;
using Microsoft.Extensions.Logging;
using Models;
using Services.IService;

namespace Services.Service;

public class GroupService : IGroupService
{
    private readonly IGroupMemberRepository _groupMemberRepository;
    private readonly IGroupRepository _groupRepository;
    private readonly ILogger<GroupService> _logger;

    public GroupService(IGroupRepository groupRepository, ILogger<GroupService> logger,
        IGroupMemberRepository groupMemberRepository)
    {
        _groupRepository = groupRepository;
        _logger = logger;
        _groupMemberRepository = groupMemberRepository;
    }

    public async Task<List<Group>> GetAllGroupsService()
    {
        try
        {
            _logger.LogInformation("Fetching all groups.");
            var groups = await _groupRepository.GetGroupsAsync();

            if (groups.Count == 0) _logger.LogWarning("No groups found.");

            return groups;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching groups.");
            throw;
        }
    }

    public async Task<Group> GetGroupByIdService(long groupId)
    {
        try
        {
            _logger.LogInformation("Fetching group by ID: {GroupId}", groupId);
            return await _groupRepository.GetByIdAsync(groupId);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, $"Group not found with ID: {groupId}");
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, $"An error occurred while fetching group with ID: {groupId}");
            throw;
        }
    }

    public async Task<Group> CreateGroupService(Group group)
    {
        try
        {
            _logger.LogInformation("Creating a new group with name: {GroupName}", group.Name);
            var newGroup = await _groupRepository.CreateGroupAsync(group);

            _logger.LogInformation("Successfully created a new group with ID: {GroupId}", newGroup.GroupId);

            var newGroupMember =
                await _groupMemberRepository.CreateNewGroupMemberAsync(newGroup.GroupId, group.CreatedBy);

            _logger.LogInformation("Successfully added creator as admin for group ID: {GroupId}", newGroup.GroupId);
            return newGroup;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while creating a group.");
            throw;
        }
    }

    public async Task<List<Group>> GetGroupsOfUserService(long userId)
    {
        try
        {
            var groups = await _groupRepository.GetGroupsOfUserAsync(userId);
            if (groups.Count == 0)
            {
                _logger.LogWarning("No groups found for user ID: {UserId}", userId);
                return new List<Group>();
            }

            _logger.LogInformation("Successfully retrieved groups for user ID: {UserId}", userId);
            return groups;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving groups of user.");
            throw new Exception("An error occurred while retrieving groups of user.", e);
        }
    }


    public async Task<Group> UpdateGroupService(Group group)
    {
        try
        {
            _logger.LogInformation("Updating group with ID: {GroupId}", group.GroupId);
            return await _groupRepository.UpdateGroupAsync(group);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while updating a group.");
            throw;
        }
    }

    public async Task DeleteGroupService(long groupId)
    {
        try
        {
            _logger.LogInformation("Deleting group with ID: {GroupId}", groupId);
            await _groupRepository.DeleteGroupAsync(groupId);

            _logger.LogInformation("Successfully deleted group with ID: {GroupId}", groupId);
        }
        catch (KeyNotFoundException e)
        {
            _logger.LogError(e, $"Group not found with ID: {groupId}");
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, $"An error occurred while deleting group with ID: {groupId}");
            throw;
        }
    }

    public async Task<List<(Group group, User creator)>> GetGroupsWithPaginationService(int offset,
        int limit)
    {
        try
        {
            var groups = await _groupRepository.GetGroupsWithPaginationAsync(offset, limit);
            return groups;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi phân trang danh sách Group! {e.Message}");
        }
    }

    public async Task<int> GetTotalGroupsCountService()
    {
        try
        {
            var totalCount = await _groupRepository.GetTotalGroupsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total groups! {e.Message}");
        }
    }

    public async Task<List<(Group group, User creator)>> SearchGroupsService(
        string? keyword,
        bool? isActive = null,
        string? privacyLevel = null,
        bool? isDeleted = false,
        int page = 1,
        int limit = 10)
    {
        var offset = (page - 1) * limit;
        return await _groupRepository.SearchGroupsAsync(
            keyword, isActive, privacyLevel, isDeleted, offset, limit);
    }
}