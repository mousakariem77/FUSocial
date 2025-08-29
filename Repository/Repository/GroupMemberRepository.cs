using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;

namespace Repository.Repository;

public class GroupMemberRepository : IGroupMemberRepository
{
    private readonly FusContext _context;
    private readonly ILogger<GroupMemberRepository> _logger;

    public GroupMemberRepository(FusContext context, ILogger<GroupMemberRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<GroupMember> CreateNewGroupMemberAsync(long groupId, long userId, string status = "approve")
    {
        try
        {
            var memberCount = await _context.GroupMembers
                .Where(gm => gm.GroupId == groupId && gm.Status == "approved")
                .CountAsync();

            var member = new GroupMember
            {
                GroupId = groupId,
                UserId = userId,
                JoinedAt = DateTime.Now,
                Role = memberCount == 0 ? "admin" : "member",
                Status = status, // pending for secret groups, approved for others
                IsActive = status == "approved" // Only active if approved
            };

            await _context.GroupMembers.AddAsync(member);
            await _context.SaveChangesAsync();

            return member;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while creating a new group member.");
            throw new Exception("An error occurred while creating a new group member.", e);
        }
    }

    public async Task<GroupMember> GetByIdAsync(long groupId)
    {
        try
        {
            var group = await _context.GroupMembers
                .FirstOrDefaultAsync();

            if (group == null)
                throw new KeyNotFoundException("Group not found!");
            return group;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching group by ID: {Message}", e.Message);
            throw new Exception("An error occurred while fetching group by ID.", e);
        }
    }

    public async Task DeleteGroupAsync(int groupId, int userId)
    {
        try
        {
            var member =
                await _context.GroupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId);

            if (member == null)
                throw new KeyNotFoundException("Member not found!");

            _context.GroupMembers.Remove(member);

            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while removing a group member.");
            throw new Exception("An error occurred while removing a group member.", e);
        }
    }

    public async Task<List<GroupMember>> GetListMemberByGroupIdAsync(long groupId)
    {
        var list = new List<GroupMember>();
        try
        {
            list = await _context.GroupMembers
                .Where(g => g.GroupId == groupId)
                .ToListAsync();

            if (list.Count <= 0)
                return new List<GroupMember>();

            return list;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving group members.");
            throw new Exception("An error occurred while retrieving group members.", e);
        }
    }

    public async Task<List<GroupMember>> GetListMemberAsync()
    {
        var list = new List<GroupMember>();
        try
        {
            list = await _context.GroupMembers.ToListAsync();

            if (list.Count <= 0)
                return new List<GroupMember>();

            return list;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving group members.");
            throw new Exception("An error occurred while retrieving group members.", e);
        }
    }

    public async Task ChangeRoleAsync(int groupId, int userId, bool isAdmin)
    {
        try
        {
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId);

            if (member == null)
                throw new KeyNotFoundException("Member not found!");

            member.Role = isAdmin ? "admin" : "member";

            _context.GroupMembers.Update(member);
            await _context.SaveChangesAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while changing the role of a group member.");
            throw new Exception("An error occurred while changing the role of a group member.", e);
        }
    }

    public async Task<GroupMember?> GetGroupMemberByUserAndGroupAsync(long userId, long groupId)
    {
        try
        {
            _logger.LogInformation("Checking membership for user {UserId} in group {GroupId}", userId, groupId);

            var groupMember = await _context.GroupMembers
                .Where(gm => gm.UserId == userId &&
                             gm.GroupId == groupId &&
                             gm.IsActive == true &&
                             (gm.IsDeleted == false || gm.IsDeleted == null))
                .FirstOrDefaultAsync();

            return groupMember;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking group membership for user {UserId} in group {GroupId}", userId,
                groupId);
            throw new Exception("An error occurred while checking group membership.", ex);
        }
    }

    // Lấy approved members
    public async Task<List<GroupMember>> GetApprovedMembersByGroupIdAsync(long groupId)
    {
        try
        {
            var list = await _context.GroupMembers
                .Include(gm => gm.User)
                .Where(g => g.GroupId == groupId &&
                            g.Status == "approved" &&
                            g.IsActive == true &&
                            (g.IsDeleted == false || g.IsDeleted == null))
                .ToListAsync();

            return list;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving approved group members.");
            throw new Exception("An error occurred while retrieving approved group members.", e);
        }
    }

    // Lấy pending requests
    public async Task<List<GroupMember>> GetPendingRequestsByGroupIdAsync(long groupId)
    {
        try
        {
            var list = await _context.GroupMembers
                .Include(gm => gm.User)
                .Where(gm => gm.GroupId == groupId &&
                             gm.Status.ToLower() == "pending" &&
                             (gm.IsDeleted == false || gm.IsDeleted == null))
                .OrderBy(gm => gm.CreatedAt)
                .ToListAsync();
            return list;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving pending group requests.");
            throw new Exception("An error occurred while retrieving pending group requests.", e);
        }
    }

    // Approve join request
    public async Task<bool> ApproveJoinRequestAsync(long groupId, long userId)
    {
        try
        {
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId &&
                                           gm.UserId == userId &&
                                           gm.Status == "pending");

            if (member == null)
                return false;

            member.Status = "approved";
            member.IsActive = true;
            member.JoinedAt = DateTime.Now;
            member.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while approving join request.");
            throw new Exception("An error occurred while approving join request.", e);
        }
    }

    // Reject join request
    public async Task<bool> RejectJoinRequestAsync(long groupId, long userId)
    {
        try
        {
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(gm => gm.GroupId == groupId &&
                                           gm.UserId == userId &&
                                           gm.Status == "pending");

            if (member == null)
                return false;

            // Option 1: Delete the request completely
            _context.GroupMembers.Remove(member);

            // Option 2: Mark as rejected (keep for audit trail)
            // member.Status = "rejected";
            // member.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while rejecting join request.");
            throw new Exception("An error occurred while rejecting join request.", e);
        }
    }

    // Check if user has pending request
    public async Task<bool> HasPendingRequestAsync(long groupId, long userId)
    {
        try
        {
            return await _context.GroupMembers
                .AnyAsync(gm => gm.GroupId == groupId &&
                                gm.UserId == userId &&
                                gm.Status == "pending");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while checking pending request.");
            throw new Exception("An error occurred while checking pending request.", e);
        }
    }
}