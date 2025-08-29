using Library.Repository.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;

namespace Repository.Repository;

public class GroupRepository : IGroupRepository
{
    private readonly FusContext _context;
    private readonly ILogger<GroupRepository> _logger;

    public GroupRepository(FusContext context, ILogger<GroupRepository> logger)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<List<Group>> GetGroupsOfUserAsync(long userId)
    {
        try
        {
            var groups = await _context.Groups
                .Where(g => g.GroupMembers.Any(m =>
                                m.UserId == userId &&
                                m.Status == "approved" &&
                                //m.IsActive == true &&
                                (m.IsDeleted == null || m.IsDeleted == false)
                            ) &&
                            (g.IsDeleted == null || g.IsDeleted == false)
                )
                .ToListAsync();

            return groups;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred while retrieving groups of user.");
            throw new Exception("An error occurred while retrieving groups of user.", e);
        }
    }

    public async Task<List<Group>> GetGroupsAsync()
    {
        try
        {
            var groups = await _context.Groups
                .Where(g => g.IsDeleted == false || g.IsDeleted == null)
                .ToListAsync();

            if (groups.Count <= 0)
                return new List<Group>();

            return groups;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching groups: {Message}", e.Message);
            throw new Exception("An error occurred while fetching groups.", e);
        }
    }

    public async Task<Group> GetByIdAsync(long groupId)
    {
        try
        {
            var group = await _context.Groups
                .Include(g => g.CreatedByNavigation) // ✅ Join lấy thông tin Admin
                .Where(g => g.GroupId == groupId)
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


    public async Task<Group> UpdateGroupAsync(Group group)
    {
        try
        {
            var groupE = await _context.Groups.FindAsync(group.GroupId);

            if (groupE == null) throw new KeyNotFoundException("Group not found!");

            groupE.Name = group.Name;
            groupE.Description = group.Description;
            groupE.CreatedBy = group.CreatedBy;
            groupE.IsActive = group.IsActive;
            groupE.PrivacyLevel = group.PrivacyLevel;
            groupE.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return groupE;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while updating group: {Message}", e.Message);
            throw new Exception("An error occurred while updating group.", e);
        }
    }

    public async Task DeleteGroupAsync(long id)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var group = await _context.Groups
                .Include(g => g.GroupMembers)
                .Include(g => g.Posts)
                .ThenInclude(p => p.Comments)
                .Include(g => g.Posts)
                .ThenInclude(p => p.Likes)
                .Include(g => g.Posts)
                .ThenInclude(p => p.PostImages)
                .FirstOrDefaultAsync(g => g.GroupId == id && (g.IsDeleted == false || g.IsDeleted == null));

            if (group == null)
                throw new KeyNotFoundException("Group not found!");

            // Soft delete the group
            group.IsDeleted = true;
            group.UpdatedAt = DateTime.Now;

            // Soft delete all group members
            foreach (var member in group.GroupMembers)
            {
                member.IsDeleted = true;
                member.UpdatedAt = DateTime.Now;
            }

            // Soft delete all posts in the group
            foreach (var post in group.Posts)
            {
                post.IsDeleted = true;
                post.UpdatedAt = DateTime.Now;

                // Soft delete all comments on the post
                foreach (var comment in post.Comments)
                {
                    comment.IsDeleted = true;
                    comment.UpdatedAt = DateTime.Now;
                }

                // Soft delete all likes on the post
                foreach (var like in post.Likes)
                {
                    like.IsDeleted = true;
                    like.UpdatedAt = DateTime.Now;
                }

                // Soft delete all post images
                foreach (var image in post.PostImages)
                {
                    image.IsDeleted = true;
                    image.UpdatedAt = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Successfully soft deleted group with ID: {GroupId}", id);
        }
        catch (Exception e)
        {
            await transaction.RollbackAsync();
            _logger.LogError("An error occurred while soft deleting group: {Message}", e.Message);
            throw new Exception("An error occurred while soft deleting group.", e);
        }
    }

    public async Task<Group> CreateGroupAsync(Group group)
    {
        try
        {
            await _context.Groups.AddAsync(group);

            await _context.SaveChangesAsync();

            return group;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while creating group: {Message}", e.Message);
            throw new Exception("An error occurred while creating group.", e);
        }
    }

    public async Task<List<Group>> listGroupsByUserIsAdminAsync(int userId)
    {
        try
        {
            var list = await (from g in _context.Groups
                join gm in _context.GroupMembers on g.GroupId equals gm.GroupId
                where gm.UserId == userId
                      && gm.Role == "admin"
                      && gm.IsActive == true
                      && (g.IsDeleted == false || g.IsDeleted == null)
                      && (gm.IsDeleted == false || gm.IsDeleted == null)
                select g).ToListAsync();

            if (list.Count <= 0)
            {
                _logger.LogWarning("No groups found for user with ID {UserId}", userId);
                return new List<Group>();
            }

            return list;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching groups by user ID: {Message}", e.Message);
            throw new Exception("An error occurred while fetching groups by user ID.", e);
        }
    }

    public async Task<List<Group>> listGroupsIsActiveAsync()
    {
        try
        {
            var groups = await _context.Groups
                .Where(g => g.IsActive == true && (g.IsDeleted == false || g.IsDeleted == null))
                .ToListAsync();

            if (groups.Count <= 0) return new List<Group>();

            return groups;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching active groups: {Message}", e.Message);
            throw new Exception("An error occurred while fetching active groups.", e);
        }
    }

    public Task<List<Group>> listGroupsUserNotJoinAsync(int userId)
    {
        throw new NotImplementedException("This method is not implemented yet.");
    }

    public async Task<List<Group>> GetGroupsUserJoinedAsMemberAsync(int userId)
    {
        try
        {
            var groupsUserJoinedAsMember = await (from gm in _context.GroupMembers
                join g in _context.Groups on gm.GroupId equals g.GroupId
                where gm.UserId == userId && gm.Role == "member" && g.IsActive == true
                      && (g.IsDeleted == false || g.IsDeleted == null)
                      && (gm.IsDeleted == false || gm.IsDeleted == null)
                select g).ToListAsync();

            return groupsUserJoinedAsMember;
        }
        catch (Exception e)
        {
            _logger.LogError("An error occurred while fetching groups user joined as member: {Message}", e.Message);
            throw new Exception("An error occurred while fetching groups user joined as member.", e);
        }
    }

    //public async Task<List<Group>> GetGroupsWithPaginationAsync(int offset, int limit)
    //{
    //    return await _context.Groups
    //        //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
    //        .Skip(offset)
    //        .Take(limit)
    //        .ToListAsync();
    //}

    public async Task<List<(Group group, User creator)>> GetGroupsWithPaginationAsync(int offset, int limit)
    {
        var result = await (from g in _context.Groups
                join u in _context.Users on g.CreatedBy equals u.UserId
                orderby g.CreatedAt descending
                select new { g, u })
            .Skip(offset)
            .Take(limit)
            .ToListAsync();

        return result.Select(x => (x.g, x.u)).ToList();
    }


    public async Task<int> GetTotalGroupsCountAsync()
    {
        return await _context.Groups
            .Where(g => g.IsDeleted == false || g.IsDeleted == null)
            .CountAsync();
    }
    public async Task<List<(Group group, User creator)>> SearchGroupsAsync(
      string? keyword,
      bool? isActive = null,
      string? privacyLevel = null,
      bool? isDeleted = false,
      int offset = 0,
      int limit = 10)
    {
        try
        {
            var query = from g in _context.Groups
                        join u in _context.Users on g.CreatedBy equals u.UserId
                        select new { g, u };

            // Filter by keyword (Name or Description)
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                // chỉ lowercase keyword thôi
                keyword = keyword.ToLower();

                query = query.Where(x =>
                    (x.g.Name != null && EF.Functions.Like(x.g.Name, $"%{keyword}%")) ||
                    (x.g.Description != null && EF.Functions.Like(x.g.Description, $"%{keyword}%")));
            }

            // Filter by IsActive
            if (isActive.HasValue)
                query = query.Where(x => x.g.IsActive == isActive);

            // Filter by PrivacyLevel
            if (!string.IsNullOrWhiteSpace(privacyLevel))
                query = query.Where(x => x.g.PrivacyLevel != null &&
                                         x.g.PrivacyLevel.ToLower() == privacyLevel.ToLower());

            // Filter by IsDeleted
            if (isDeleted.HasValue)
                query = query.Where(x => x.g.IsDeleted == isDeleted);
            else
                query = query.Where(x => x.g.IsDeleted == false || x.g.IsDeleted == null);

            // Pagination + Sorting (use x.g.CreatedAt)
            var result = await query
                .OrderByDescending(x => x.g.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();

            // Return tuple (Group, User)
            return result.Select(x => (x.g, x.u)).ToList();
        }
        catch (Exception e)
        {
            _logger.LogError("Error while searching groups: {Message}", e.Message);
            throw new Exception("Error while searching groups.", e);
        }
    }



}