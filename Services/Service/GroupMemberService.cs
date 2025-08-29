using Library.Repository.Interface;
using Microsoft.Extensions.Logging;
using Models;
using Services.IService;

namespace Services.Service;

public class GroupMemberService : IGroupMemberService
{
    private readonly IGroupMemberRepository _groupMemberRepository;
    private readonly ILogger<GroupMemberService> _logger;

    public GroupMemberService(IGroupMemberRepository groupMemberRepository, ILogger<GroupMemberService> logger)
    {
        _groupMemberRepository = groupMemberRepository;
        _logger = logger;
    }

    public async Task<List<GroupMember>> GetListGroupMemberByGroupIdService(long groupId)
    {
        try
        {
            _logger.LogInformation("Fetching list of group members for group ID {GroupId}", groupId);

            var members = await _groupMemberRepository.GetListMemberByGroupIdAsync(groupId);

            if (members.Count == 0) _logger.LogWarning("No members found for group ID {GroupId}", groupId);

            return members;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching group members for group ID {GroupId}", groupId);
            throw;
        }
    }

    public async Task<GroupMember> GetGroupMemberByIdService(long groupId)
    {
        try
        {
            _logger.LogInformation("Fetching group by ID: {GroupId}", groupId);
            return await _groupMemberRepository.GetByIdAsync(groupId);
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

    public async Task<List<GroupMember>> GetListGroupMemberService()
    {
        try
        {
            _logger.LogInformation("Fetching list of group members");

            var members = await _groupMemberRepository.GetListMemberAsync();

            if (members.Count == 0) _logger.LogWarning("No members found");

            return members;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while fetching group members");
            throw;
        }
    }

    public async Task<GroupMember> CreateGroupMemberService(long groupId, long userId, string status)
    {
        try
        {
            return await _groupMemberRepository.CreateNewGroupMemberAsync(groupId, userId, status);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error in CreateGroupMemberService with status");
            throw;
        }
    }

    public async Task DeleteGroupMemberService(long groupId, long userId)
    {
        try
        {
            _logger.LogInformation("Deleting member with user ID {UserId} from group ID {GroupId}", userId, groupId);

            await _groupMemberRepository.DeleteGroupAsync((int)groupId, (int)userId);

            _logger.LogInformation("Successfully deleted member with user ID {UserId} from group ID {GroupId}", userId,
                groupId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while deleting member with user ID {UserId} from group ID {GroupId}",
                userId, groupId);
            throw;
        }
    }

    public async Task ChangeRoleService(int groupId, int userId, bool isAdmin)
    {
        try
        {
            _logger.LogInformation("Changing role for member with user ID {UserId} in group ID {GroupId} to {Role}",
                userId, groupId, isAdmin ? "admin" : "member");

            await _groupMemberRepository.ChangeRoleAsync(groupId, userId, isAdmin);

            _logger.LogInformation(
                "Successfully changed role for member with user ID {UserId} in group ID {GroupId} to {Role}", userId,
                groupId, isAdmin ? "admin" : "member");
        }
        catch (Exception e)
        {
            _logger.LogError(e,
                "An error occurred while changing role for member with user ID {UserId} in group ID {GroupId}", userId,
                groupId);
            throw;
        }
    }

    public async Task<GroupMember?> GetGroupMemberByUserAndGroupAsync(long userId, long groupId)
    {
        try
        {
            _logger.LogInformation("Checking membership for user {UserId} in group {GroupId}", userId, groupId);

            var groupMember = await _groupMemberRepository.GetGroupMemberByUserAndGroupAsync(userId, groupId);

            if (groupMember != null)
                _logger.LogInformation("User {UserId} is a member of group {GroupId} with role {Role}",
                    userId, groupId, groupMember.Role);
            else
                _logger.LogInformation("User {UserId} is not a member of group {GroupId}", userId, groupId);

            return groupMember;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while checking membership for user {UserId} in group {GroupId}",
                userId, groupId);
            throw;
        }
    }

    public async Task<List<GroupMember>> GetApprovedMembersService(long groupId)
    {
        try
        {
            return await _groupMemberRepository.GetApprovedMembersByGroupIdAsync(groupId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error in GetApprovedMembersService");
            throw;
        }
    }

    public async Task<List<GroupMember>> GetPendingRequestsService(long groupId)
    {
        try
        {
            return await _groupMemberRepository.GetPendingRequestsByGroupIdAsync(groupId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error in GetPendingRequestsService");
            throw;
        }
    }

    public async Task<bool> ApproveJoinRequestService(long groupId, long userId)
    {
        try
        {
            return await _groupMemberRepository.ApproveJoinRequestAsync(groupId, userId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error in ApproveJoinRequestService");
            throw;
        }
    }

    public async Task<bool> RejectJoinRequestService(long groupId, long userId)
    {
        try
        {
            return await _groupMemberRepository.RejectJoinRequestAsync(groupId, userId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error in RejectJoinRequestService");
            throw;
        }
    }
}