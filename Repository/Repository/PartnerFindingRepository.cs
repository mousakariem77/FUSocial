using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class PartnerFindingRepository : IPartnerFindingRepository
{
    private readonly FusContext _context;
    private readonly ILogger<PartnerFindingRepository> _logger;

    public PartnerFindingRepository(FusContext context, ILogger<PartnerFindingRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PartnerFindingPost> CreatePartnerFindingPostAsync(PartnerFindingPost item)
    {
        if (item == null)
        {
            _logger.LogWarning("Attempted to create PartnerFindingPost with null item");
            throw new ArgumentNullException(nameof(item));
        }

        if (string.IsNullOrWhiteSpace(item.Title))
        {
            _logger.LogWarning("Attempted to create PartnerFindingPost with empty title");
            throw new ArgumentException("Title cannot be empty", nameof(item));
        }

        if (item.CreatedBy <= 0)
        {
            _logger.LogWarning("Attempted to create PartnerFindingPost with invalid CreatedBy: {CreatedBy}",
                item.CreatedBy);
            throw new ArgumentException("CreatedBy must be a valid user ID", nameof(item));
        }

        try
        {
            _logger.LogInformation("Creating new PartnerFindingPost: {Title} for user {UserId}", item.Title,
                item.CreatedBy);

            item.Status = "open";
            item.CreateAt = DateTime.Now;
            item.UpdateAt = DateTime.Now;
            item.IsDelete = false;

            await _context.PartnerFindingPosts.AddAsync(item);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully created PartnerFindingPost with ID {PostId}",
                item.PartnerFindingPostId);
            return item;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating PartnerFindingPost: {Title}", item?.Title);
            throw;
        }
    }

    public async Task<PartnerFindingPost> GetPartnerFindingPostByIdAsync(long partnerFindingPostId)
    {
        if (partnerFindingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", partnerFindingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(partnerFindingPostId));
        }

        try
        {
            var post = await _context.PartnerFindingPosts
                .FirstOrDefaultAsync(p => p.PartnerFindingPostId == partnerFindingPostId /*&& (bool)!p.IsDelete*/);

            if (post == null)
            {
                _logger.LogWarning("PartnerFindingPost with ID {PostId} not found or deleted", partnerFindingPostId);
                throw new KeyNotFoundException($"PartnerFindingPost with ID {partnerFindingPostId} not found.");
            }

            return post;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPost with ID {PostId}",
                partnerFindingPostId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPost>> GetAllPartnerFindingPostsAsync()
    {
        try
        {
            var posts = await _context.PartnerFindingPosts
                .Include(p => p.CreatedByNavigation)
                .Where(p => (bool)!p.IsDelete)
                .OrderByDescending(p => p.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {PostCount} PartnerFindingPosts", posts.Count);
            return posts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all PartnerFindingPosts");
            throw;
        }
    }

    public async Task<PartnerFindingPost> UpdatePartnerFindingPostAsync(PartnerFindingPost partnerFindingPost)
    {
        if (partnerFindingPost == null)
        {
            _logger.LogWarning("Attempted to update PartnerFindingPost with null object");
            throw new ArgumentNullException(nameof(partnerFindingPost));
        }

        if (partnerFindingPost.PartnerFindingPostId <= 0)
        {
            _logger.LogWarning("Attempted to update PartnerFindingPost with invalid ID: {PostId}",
                partnerFindingPost.PartnerFindingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(partnerFindingPost));
        }

        if (string.IsNullOrWhiteSpace(partnerFindingPost.Title))
        {
            _logger.LogWarning("Attempted to update PartnerFindingPost with empty title");
            throw new ArgumentException("Title cannot be empty", nameof(partnerFindingPost));
        }

        try
        {
            _logger.LogInformation("Updating PartnerFindingPost with ID {PostId}",
                partnerFindingPost.PartnerFindingPostId);

            var existingPost = await _context.PartnerFindingPosts
                .FirstOrDefaultAsync(p =>
                    p.PartnerFindingPostId == partnerFindingPost.PartnerFindingPostId && (bool)!p.IsDelete);

            if (existingPost == null)
            {
                _logger.LogWarning("PartnerFindingPost with ID {PostId} not found for update",
                    partnerFindingPost.PartnerFindingPostId);
                throw new KeyNotFoundException(
                    $"PartnerFindingPost with ID {partnerFindingPost.PartnerFindingPostId} not found.");
            }

            // Cập nhật các thuộc tính
            existingPost.Title = partnerFindingPost.Title;
            existingPost.Description = partnerFindingPost.Description;
            existingPost.Requirements = partnerFindingPost.Requirements;
            existingPost.Status = partnerFindingPost.Status;
            existingPost.UpdateAt = DateTime.Now;

            _context.PartnerFindingPosts.Update(existingPost);
            await _context.SaveChangesAsync();

            _logger.LogInformation("PartnerFindingPost with ID {PostId} updated successfully",
                partnerFindingPost.PartnerFindingPostId);
            return existingPost;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating PartnerFindingPost with ID {PostId}",
                partnerFindingPost?.PartnerFindingPostId);
            throw;
        }
    }

    public async Task DeletePartnerFindingPostAsync(long partnerFindingPostId)
    {
        if (partnerFindingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided for deletion: {PostId}", partnerFindingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(partnerFindingPostId));
        }

        try
        {
            _logger.LogInformation("Deleting PartnerFindingPost with ID {PostId}", partnerFindingPostId);

            var post = await _context.PartnerFindingPosts
                .FirstOrDefaultAsync(p => p.PartnerFindingPostId == partnerFindingPostId && (bool)!p.IsDelete);

            if (post == null)
            {
                _logger.LogWarning("PartnerFindingPost with ID {PostId} not found for deletion", partnerFindingPostId);
                throw new KeyNotFoundException($"PartnerFindingPost with ID {partnerFindingPostId} not found.");
            }

            post.IsDelete = true;
            post.UpdateAt = DateTime.Now;

            _context.PartnerFindingPosts.Update(post);
            await _context.SaveChangesAsync();

            _logger.LogInformation("PartnerFindingPost with ID {PostId} marked as deleted", partnerFindingPostId);
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting PartnerFindingPost with ID {PostId}",
                partnerFindingPostId);
            throw;
        }
    }

    // Methods bổ sung hữu ích
    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserAsync(long userId)
    {
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid user ID provided: {UserId}", userId);
            throw new ArgumentException("User ID must be greater than 0", nameof(userId));
        }

        try
        {
            var posts = await _context.PartnerFindingPosts
                .Where(p => p.CreatedBy == userId && (bool)!p.IsDelete)
                .OrderByDescending(p => p.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {PostCount} PartnerFindingPosts for user {UserId}", posts.Count, userId);
            return posts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPosts for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsByStatusAsync(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            _logger.LogWarning("Invalid status provided for search");
            throw new ArgumentException("Status cannot be empty", nameof(status));
        }

        try
        {
            var posts = await _context.PartnerFindingPosts
                .Where(p => p.Status == status && (bool)!p.IsDelete)
                .OrderByDescending(p => p.CreateAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {PostCount} PartnerFindingPosts with status {Status}", posts.Count,
                status);
            return posts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving PartnerFindingPosts with status {Status}", status);
            throw;
        }
    }

    public async Task<bool> UpdatePartnerFindingPostStatusAsync(long partnerFindingPostId, string status)
    {
        if (partnerFindingPostId <= 0)
        {
            _logger.LogWarning("Invalid PartnerFindingPost ID provided: {PostId}", partnerFindingPostId);
            throw new ArgumentException("PartnerFindingPost ID must be greater than 0", nameof(partnerFindingPostId));
        }

        if (string.IsNullOrWhiteSpace(status))
        {
            _logger.LogWarning("Invalid status provided for update");
            throw new ArgumentException("Status cannot be empty", nameof(status));
        }

        try
        {
            var post = await _context.PartnerFindingPosts
                .FirstOrDefaultAsync(p => p.PartnerFindingPostId == partnerFindingPostId && (bool)!p.IsDelete);

            if (post == null)
            {
                _logger.LogWarning("PartnerFindingPost with ID {PostId} not found for status update",
                    partnerFindingPostId);
                return false;
            }

            post.Status = status;
            post.UpdateAt = DateTime.Now;

            _context.PartnerFindingPosts.Update(post);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully updated status of PartnerFindingPost {PostId} to {Status}",
                partnerFindingPostId, status);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating status of PartnerFindingPost {PostId}",
                partnerFindingPostId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsWithPaginationAsync(int offset, int limit)
    {
        return await _context.PartnerFindingPosts
            /*.Where(m => m.IsDelete == false)*/ // Nếu cần lọc theo `IsDelete`
            .Include(p => p.CreatedByNavigation)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalPartnerFindingPostsCountAsync()
    {
        return await _context.PartnerFindingPosts
            //.Where(m => m.IsDelete == false)  // Nếu cần lọc theo `IsDelete`
            .CountAsync();
    }


    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserIdWithPaginationAsync(long userId,
        int offset, int limit)
    {
        try
        {
            return await _context.PartnerFindingPosts
                .Where(p => p.CreatedBy == userId && (p.IsDelete == null || p.IsDelete == false))
                .Include(p => p.CreatedByNavigation)
                .Include(p => p.PartnerFindingPostMembers)
                .OrderByDescending(p => p.CreateAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Error retrieving partner finding posts for user {userId} with pagination: {ex.Message}");
            return new List<PartnerFindingPost>();
        }
    }


    public async Task<int> GetPartnerFindingPostsCountByUserIdAsync(long groupId)
    {
        try
        {
            return await _context.PartnerFindingPosts
                .Where(p => p.IsDelete == null || p.IsDelete == false)
                .CountAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting partner finding posts count for group {groupId}: {ex.Message}");
            return 0;
        }
    }

    public async Task<List<PartnerFindingPost>> SearchPartnerFindingPostsAsync(
    string? requirementsKeyword,
    string? status,
    long? createdBy,
    bool? isDeleted)
    {
        var query = _context.PartnerFindingPosts
            .Include(p => p.CreatedByNavigation)
            .Include(p => p.PartnerFindingPostMembers)
            .AsQueryable();

        // Search requirements/title (case-insensitive)
        if (!string.IsNullOrWhiteSpace(requirementsKeyword))
        {
            query = query.Where(p =>
                (p.Title != null && EF.Functions.Like(
                    EF.Functions.Collate(p.Title, "SQL_Latin1_General_CP1_CI_AI"), $"%{requirementsKeyword}%")) ||
                (p.Requirements != null && EF.Functions.Like(
                    EF.Functions.Collate(p.Requirements, "SQL_Latin1_General_CP1_CI_AI"), $"%{requirementsKeyword}%")));
        }


        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status == status);

        if (createdBy.HasValue)
            query = query.Where(p => p.CreatedBy == createdBy.Value);

        if (isDeleted.HasValue)
            query = query.Where(p => p.IsDelete == isDeleted.Value);

        return await query
            .OrderByDescending(p => p.CreateAt)
            .ToListAsync();
    }

    public async Task<PartnerFindingPost> UpdatePartnerFindingPostAsAdminAsync(PartnerFindingPost post, long adminId)
    {
        var existingPost = await _context.PartnerFindingPosts.FindAsync(post.PartnerFindingPostId);
        if (existingPost == null) return null;

        // ĐÚNG: Chỉ update field cần thiết
        existingPost.IsDelete = post.IsDelete;
        existingPost.UpdateAt = DateTime.UtcNow;
        // Có thể thêm AdminId nếu cần track ai đã update

        await _context.SaveChangesAsync();
        return existingPost;
    }

}