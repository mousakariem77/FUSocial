using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class PartnerFindingMemberRepository : IPartnerFindingMemberRepository
{
    private readonly FusContext _context;
    private readonly ILogger<PartnerFindingMemberRepository> _logger;

    public PartnerFindingMemberRepository(FusContext context, ILogger<PartnerFindingMemberRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PartnerFindingPostMember> CreatePartnerFindingMemberAsync(
        PartnerFindingPostMember partnerFindingPostMember)
    {
        if (partnerFindingPostMember == null)
        {
            _logger.LogWarning("Attempted to create PartnerFindingPostMember with null item");
            throw new ArgumentNullException(nameof(partnerFindingPostMember));
        }

        if (partnerFindingPostMember.PartnerFindingPostId <= 0)
        {
            _logger.LogWarning(
                "Attempted to create PartnerFindingPostMember with invalid PartnerFindingPostId: {PostId}",
                partnerFindingPostMember.PartnerFindingPostId);
            throw new ArgumentException("PartnerFindingPostId must be greater than 0",
                nameof(partnerFindingPostMember));
        }

        if (partnerFindingPostMember.UserId <= 0)
        {
            _logger.LogWarning("Attempted to create PartnerFindingPostMember with invalid UserId: {UserId}",
                partnerFindingPostMember.UserId);
            throw new ArgumentException("UserId must be greater than 0", nameof(partnerFindingPostMember));
        }

        try
        {
            // Check if member already exists
            var existingMember = await _context.PartnerFindingPostMembers
                .FirstOrDefaultAsync(m => m.PartnerFindingPostId == partnerFindingPostMember.PartnerFindingPostId &&
                                          m.UserId == partnerFindingPostMember.UserId);

            if (existingMember != null)
            {
                _logger.LogWarning("Member already exists for PostId {PostId} and UserId {UserId}",
                    partnerFindingPostMember.PartnerFindingPostId, partnerFindingPostMember.UserId);
                throw new InvalidOperationException(
                    $"Member already exists for PostId {partnerFindingPostMember.PartnerFindingPostId} and UserId {partnerFindingPostMember.UserId}");
            }

            _logger.LogInformation("Creating new PartnerFindingPostMember: PostId {PostId}, UserId {UserId}",
                partnerFindingPostMember.PartnerFindingPostId, partnerFindingPostMember.UserId);

            partnerFindingPostMember.Status = partnerFindingPostMember.Status ?? "pending";
            partnerFindingPostMember.Role = partnerFindingPostMember.Role ?? "member";
            partnerFindingPostMember.CreateAt = DateTime.Now;
            partnerFindingPostMember.UpdateAt = DateTime.Now;

            await _context.PartnerFindingPostMembers.AddAsync(partnerFindingPostMember);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully created PartnerFindingPostMember with ID {MemberId}",
                partnerFindingPostMember.PartnerFindingPostMemberId);
            return partnerFindingPostMember;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error occurred while creating PartnerFindingPostMember: PostId {PostId}, UserId {UserId}",
                partnerFindingPostMember?.PartnerFindingPostId, partnerFindingPostMember?.UserId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> CreateListPartnerFindingMemberAsync(
        List<PartnerFindingPostMember> listMember)
    {
        if (listMember == null || !listMember.Any())
        {
            _logger.LogWarning("Attempted to create PartnerFindingPostMember list with null or empty list");
            throw new ArgumentException("Member list cannot be null or empty", nameof(listMember));
        }

        try
        {
            _logger.LogInformation("Creating {Count} PartnerFindingPostMembers", listMember.Count);

            var validMembers = new List<PartnerFindingPostMember>();
            var now = DateTime.Now;

            foreach (var member in listMember)
            {
                if (member.PartnerFindingPostId <= 0 || member.UserId <= 0)
                {
                    _logger.LogWarning("Skipping invalid member: PostId {PostId}, UserId {UserId}",
                        member.PartnerFindingPostId, member.UserId);
                    continue;
                }

                // Check if member already exists
                var existingMember = await _context.PartnerFindingPostMembers
                    .FirstOrDefaultAsync(m => m.PartnerFindingPostId == member.PartnerFindingPostId &&
                                              m.UserId == member.UserId);

                if (existingMember != null)
                {
                    _logger.LogWarning("Member already exists for PostId {PostId} and UserId {UserId}, skipping",
                        member.PartnerFindingPostId, member.UserId);
                    continue;
                }

                member.CreateAt = now;
                member.UpdateAt = now;

                validMembers.Add(member);
            }

            if (!validMembers.Any())
            {
                _logger.LogWarning("No valid members to create");
                return new List<PartnerFindingPostMember>();
            }

            await _context.PartnerFindingPostMembers.AddRangeAsync(validMembers);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully created {Count} PartnerFindingPostMembers", validMembers.Count);
            return validMembers;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating PartnerFindingPostMember list");
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberAsync()
    {
        try
        {
            var members = await _context.PartnerFindingPostMembers
                .Include(m => m.PartnerFindingPost)
                .Include(m => m.User)
                .OrderByDescending(m => m.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {MemberCount} PartnerFindingPostMembers", members.Count);
            return members;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all PartnerFindingPostMembers");
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberByPostIdAsync(long findingPostId)
    {
        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        try
        {
            var members = await _context.PartnerFindingPostMembers
                .Include(m => m.User)
                .Where(m => m.PartnerFindingPostId == findingPostId)
                .OrderByDescending(m => m.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {MemberCount} PartnerFindingPostMembers for PostId {PostId}",
                members.Count, findingPostId);
            return members;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPostMembers for PostId {PostId}",
                findingPostId);
            throw;
        }
    }

    public async Task<PartnerFindingPostMember> GetPartnerFindingMemberByPostIdAsync(long findingPostId)
    {
        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        try
        {
            var member = await _context.PartnerFindingPostMembers
                .Include(m => m.User)
                .Include(m => m.PartnerFindingPost)
                .FirstOrDefaultAsync(m => m.PartnerFindingPostId == findingPostId);

            if (member == null)
            {
                _logger.LogWarning("PartnerFindingPostMember with PostId {PostId} not found", findingPostId);
                throw new KeyNotFoundException($"PartnerFindingPostMember with PostId {findingPostId} not found.");
            }

            return member;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPostMember with PostId {PostId}",
                findingPostId);
            throw;
        }
    }

    public async Task DeletePartnerFindingMemberAsync(long findingPostId, long userId)
    {
        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided for deletion: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        if (userId <= 0)
        {
            _logger.LogWarning("Invalid User ID provided for deletion: {UserId}", userId);
            throw new ArgumentException("User ID must be greater than 0", nameof(userId));
        }

        try
        {
            _logger.LogInformation("Deleting PartnerFindingPostMember with PostId {PostId} and UserId {UserId}",
                findingPostId, userId);

            var member = await _context.PartnerFindingPostMembers
                .FirstOrDefaultAsync(m => m.PartnerFindingPostId == findingPostId && m.UserId == userId);

            if (member == null)
            {
                _logger.LogWarning(
                    "PartnerFindingPostMember with PostId {PostId} and UserId {UserId} not found for deletion",
                    findingPostId, userId);
                throw new KeyNotFoundException(
                    $"PartnerFindingPostMember with PostId {findingPostId} and UserId {userId} not found.");
            }

            _context.PartnerFindingPostMembers.Remove(member);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "PartnerFindingPostMember with PostId {PostId} and UserId {UserId} deleted successfully",
                findingPostId, userId);
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error occurred while deleting PartnerFindingPostMember with PostId {PostId} and UserId {UserId}",
                findingPostId, userId);
            throw;
        }
    }

    public async Task DeletePartnerFindingMemberByPostIdAsync(long findingPostId)
    {
        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided for deletion: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        try
        {
            _logger.LogInformation("Deleting all PartnerFindingPostMembers with PostId {PostId}", findingPostId);

            var members = await _context.PartnerFindingPostMembers
                .Where(m => m.PartnerFindingPostId == findingPostId)
                .ToListAsync();

            if (!members.Any())
            {
                _logger.LogInformation("No PartnerFindingPostMembers found for PostId {PostId}", findingPostId);
                return;
            }

            _context.PartnerFindingPostMembers.RemoveRange(members);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted {Count} PartnerFindingPostMembers for PostId {PostId}",
                members.Count, findingPostId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting PartnerFindingPostMembers for PostId {PostId}",
                findingPostId);
            throw;
        }
    }

    public async Task<PartnerFindingPostMember> UpdateRolePartnerFindingMemberByPostIdAsync(long findingPostId,
        long userId, string role)
    {
        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        if (userId <= 0)
        {
            _logger.LogWarning("Invalid User ID provided: {UserId}", userId);
            throw new ArgumentException("User ID must be greater than 0", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(role))
        {
            _logger.LogWarning("Invalid role provided for update");
            throw new ArgumentException("Role cannot be empty", nameof(role));
        }

        try
        {
            _logger.LogInformation(
                "Updating role of PartnerFindingPostMember with PostId {PostId} and UserId {UserId} to {Role}",
                findingPostId, userId, role);

            var member = await _context.PartnerFindingPostMembers
                .FirstOrDefaultAsync(m => m.PartnerFindingPostId == findingPostId && m.UserId == userId);

            if (member == null)
            {
                _logger.LogWarning(
                    "PartnerFindingPostMember with PostId {PostId} and UserId {UserId} not found for role update",
                    findingPostId, userId);
                throw new KeyNotFoundException(
                    $"PartnerFindingPostMember with PostId {findingPostId} and UserId {userId} not found.");
            }

            member.Role = role;
            member.UpdateAt = DateTime.Now;

            _context.PartnerFindingPostMembers.Update(member);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully updated role of PartnerFindingPostMember {MemberId} to {Role}",
                member.PartnerFindingPostMemberId, role);
            return member;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error occurred while updating role of PartnerFindingPostMember with PostId {PostId} and UserId {UserId}",
                findingPostId, userId);
            throw;
        }
    }

    public async Task<PartnerFindingPostMember> UpdateStatusPartnerFindingMemberByPostIdAsync(long findingPostId,
        long userId, string status)
    {
        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        if (userId <= 0)
        {
            _logger.LogWarning("Invalid User ID provided: {UserId}", userId);
            throw new ArgumentException("User ID must be greater than 0", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(status))
        {
            _logger.LogWarning("Invalid status provided for update");
            throw new ArgumentException("Status cannot be empty", nameof(status));
        }

        try
        {
            _logger.LogInformation(
                "Updating status of PartnerFindingPostMember with PostId {PostId} and UserId {UserId} to {Status}",
                findingPostId, userId, status);

            var member = await _context.PartnerFindingPostMembers
                .FirstOrDefaultAsync(m => m.PartnerFindingPostId == findingPostId && m.UserId == userId);

            if (member == null)
            {
                _logger.LogWarning(
                    "PartnerFindingPostMember with PostId {PostId} and UserId {UserId} not found for status update",
                    findingPostId, userId);
                throw new KeyNotFoundException(
                    $"PartnerFindingPostMember with PostId {findingPostId} and UserId {userId} not found.");
            }

            member.Status = status;
            member.UpdateAt = DateTime.Now;

            _context.PartnerFindingPostMembers.Update(member);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully updated status of PartnerFindingPostMember {MemberId} to {Status}",
                member.PartnerFindingPostMemberId, status);
            return member;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error occurred while updating status of PartnerFindingPostMember with PostId {PostId} and UserId {UserId}",
                findingPostId, userId);
            throw;
        }
    }

    // Additional useful methods

    public async Task<PartnerFindingPostMember> GetPartnerFindingMemberByUserIdAndPostIdAsync(long userId,
        long findingPostId)
    {
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid User ID provided: {UserId}", userId);
            throw new ArgumentException("User ID must be greater than 0", nameof(userId));
        }

        if (findingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", findingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(findingPostId));
        }

        try
        {
            var member = await _context.PartnerFindingPostMembers
                .Include(m => m.User)
                .Include(m => m.PartnerFindingPost)
                .FirstOrDefaultAsync(m => m.UserId == userId && m.PartnerFindingPostId == findingPostId);

            if (member == null)
            {
                _logger.LogWarning("PartnerFindingPostMember with UserId {UserId} and PostId {PostId} not found",
                    userId, findingPostId);
                throw new KeyNotFoundException(
                    $"PartnerFindingPostMember with UserId {userId} and PostId {findingPostId} not found.");
            }

            return member;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error occurred while retrieving PartnerFindingPostMember with UserId {UserId} and PostId {PostId}",
                userId, findingPostId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> GetPartnerFindingMembersByUserIdAsync(long userId)
    {
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid User ID provided: {UserId}", userId);
            throw new ArgumentException("User ID must be greater than 0", nameof(userId));
        }

        try
        {
            var members = await _context.PartnerFindingPostMembers
                .Include(m => m.PartnerFindingPost)
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {MemberCount} PartnerFindingPostMembers for UserId {UserId}",
                members.Count, userId);
            return members;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPostMembers for UserId {UserId}",
                userId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> GetPartnerFindingMembersByStatusAsync(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            _logger.LogWarning("Invalid status provided for search");
            throw new ArgumentException("Status cannot be empty", nameof(status));
        }

        try
        {
            var members = await _context.PartnerFindingPostMembers
                .Include(m => m.User)
                .Include(m => m.PartnerFindingPost)
                .Where(m => m.Status == status)
                .OrderByDescending(m => m.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {MemberCount} PartnerFindingPostMembers with status {Status}",
                members.Count, status);
            return members;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPostMembers with status {Status}",
                status);
            throw;
        }
    }
}