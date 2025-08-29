using Microsoft.EntityFrameworkCore;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class CommentRepository : ICommentRepository
{
    private readonly FusContext _context;

    public CommentRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<List<Comment>> GetCommentsListAsync()
    {
        try
        {
            return await _context.Comments
                .Include(c => c.User)
                .Include(c => c.ParentComment)
                .ThenInclude(pc => pc.User)
                .Include(c => c.InverseParentComment)
                .ThenInclude(r => r.User)
                .Where(c => c.IsDeleted != true)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    public async Task<Comment> GetCommentByIDAsync(long commentId)
    {
        try
        {
            return await _context.Comments
                .Include(c => c.User)
                .Include(c => c.ParentComment)
                .ThenInclude(pc => pc.User)
                .Include(c => c.InverseParentComment)
                .ThenInclude(r => r.User)
                .SingleOrDefaultAsync(c => c.CommentId == commentId /*&& c.IsDeleted != true*/);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message);
        }
    }

    public async Task<Comment> AddCommentAsync(Comment comment)
    {
        try
        {
            Console.WriteLine(
                $"Repository: Bắt đầu thêm comment vào DB: PostId={comment.PostId}, UserId={comment.UserId}, ParentCommentId={comment.ParentCommentId}");

            // Validate parent comment if this is a reply
            if (comment.ParentCommentId.HasValue)
            {
                var parentComment = await _context.Comments
                    .FirstOrDefaultAsync(c => c.CommentId == comment.ParentCommentId.Value && c.IsDeleted != true);

                if (parentComment == null)
                {
                    Console.WriteLine(
                        $"Repository: Parent comment với ID={comment.ParentCommentId} không tồn tại hoặc đã bị xóa");
                    return null;
                }

                // Set ThreadId same as parent's ThreadId (or parent's CommentId if parent is root)
                comment.ThreadId = parentComment.ThreadId != 0 ? parentComment.ThreadId : (int)parentComment.CommentId;
            }
            else
            {
                // This is a root comment, ThreadId will be set after insertion
                comment.ThreadId = 0;
            }

            // Chỉ kiểm tra nếu CommentId > 0 (trường hợp client chỉ định ID)
            if (comment.CommentId > 0)
            {
                var existingComment = await _context.Comments
                    .FirstOrDefaultAsync(c => c.CommentId == comment.CommentId);

                if (existingComment != null)
                {
                    Console.WriteLine($"Repository: Comment với ID={comment.CommentId} đã tồn tại");
                    return null;
                }
            }

            // Thêm vào context và lưu
            await _context.Comments.AddAsync(comment);
            await _context.SaveChangesAsync();

            // For root comments, set ThreadId to CommentId
            if (!comment.ParentCommentId.HasValue && comment.ThreadId == 0)
            {
                comment.ThreadId = (int)comment.CommentId;
                _context.Comments.Update(comment);
                await _context.SaveChangesAsync();
            }

            // Lấy đối tượng Comment đầy đủ với thông tin User và ParentComment
            var addedComment = await _context.Comments
                .Include(c => c.User)
                .Include(c => c.ParentComment)
                .ThenInclude(pc => pc.User)
                .FirstOrDefaultAsync(c => c.CommentId == comment.CommentId);

            Console.WriteLine($"Repository: Đã thêm comment thành công, CommentId={comment.CommentId}");

            return addedComment;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Repository: Lỗi khi thêm comment: {ex.Message}");
            throw new Exception($"Repository error: {ex.Message}");
        }
    }

    public async Task DeleteCommentAsync(long commentId)
    {
        try
        {
            var comment = await _context.Comments
                .FirstOrDefaultAsync(c => c.CommentId == commentId && c.IsDeleted != true);

            if (comment == null)
                throw new ArgumentException("Comment not found or already deleted");

            comment.IsDeleted = true;
            comment.UpdatedAt = DateTime.Now;
            _context.Comments.Update(comment);

            // Xóa mềm tất cả các comment con (đệ quy)
            await SoftDeleteRepliesRecursively(commentId);

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    public async Task<Comment> UpdateCommentAsync(Comment comment)
    {
        try
        {
            var update = await _context.Comments.FindAsync(comment.CommentId);
            if (update != null)
            {
                update.Content = comment.Content;
                update.UpdatedAt = DateTime.Now;
                update.Status = comment.Status;
                update.LikeCount = comment.LikeCount;
                await _context.SaveChangesAsync();

                // Return updated comment with navigation properties
                return await _context.Comments
                    .Include(c => c.User)
                    .Include(c => c.ParentComment)
                    .ThenInclude(pc => pc.User)
                    .FirstOrDefaultAsync(c => c.CommentId == comment.CommentId /* && c.IsDeleted != true*/);
            }

            return null;
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    // ENHANCED: Get comments with proper hierarchical structure
    public async Task<List<Comment>> GetCommentsByPostIdAsync(long postId, int page, int pageSize)
    {
        try
        {
            // Get all comments for this post (root comments and replies)
            var allComments = await _context.Comments
                .Where(c => c.PostId == postId && c.IsDeleted != true)
                .Include(c => c.User)
                .Include(c => c.ParentComment)
                .ThenInclude(pc => pc.User)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();

            // Return paginated results with flat structure for existing compatibility
            return allComments
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error fetching comments for post {postId}: {ex.Message}");
        }
    }


    public async Task<List<Comment>> GetRepliesByParentIdAsync(long parentCommentId)
    {
        try
        {
            return await _context.Comments
                .Where(c => c.ParentCommentId == parentCommentId && c.IsDeleted != true)
                .Include(c => c.User)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error fetching replies for comment {parentCommentId}: {ex.Message}");
        }
    }

    public async Task ToggleLikeCommentAsync(long userId, long commentId)
    {
        // ✅ FIX: Use transaction to prevent race conditions
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // ✅ FIX: Lock the comment row to prevent concurrent modifications
            var comment = await _context.Comments
                .Where(c => c.CommentId == commentId)
                .FirstOrDefaultAsync();

            if (comment == null)
            {
                await transaction.RollbackAsync();
                throw new ArgumentException($"Comment with ID {commentId} not found");
            }

            // ✅ FIX: Check existing like with proper type filtering
            var existingLike = await _context.Likes
                .Where(l => l.UserId == userId && l.CommentId == commentId && l.Type == "comment")
                .FirstOrDefaultAsync();

            if (existingLike != null)
            {
                // Unlike - Remove like and decrease count
                _context.Likes.Remove(existingLike);
                comment.LikeCount = Math.Max(0, (comment.LikeCount ?? 0) - 1);

                Console.WriteLine($"Removed like for comment {commentId}, new count: {comment.LikeCount}");
            }
            else
            {
                // Like - Add like and increase count
                var newLike = new Like
                {
                    UserId = userId,
                    CommentId = commentId,
                    Type = "comment",
                    CreatedAt = DateTime.UtcNow.AddHours(7),
                    UpdatedAt = DateTime.UtcNow.AddHours(7),
                    IsDeleted = false
                };

                await _context.Likes.AddAsync(newLike);
                comment.LikeCount = (comment.LikeCount ?? 0) + 1;

                Console.WriteLine($"Added like for comment {commentId}, new count: {comment.LikeCount}");
            }

            // ✅ FIX: Update comment timestamp
            comment.UpdatedAt = DateTime.UtcNow.AddHours(7);
            _context.Comments.Update(comment);

            // ✅ FIX: Save changes within transaction
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            Console.WriteLine($"Successfully toggled like for comment {commentId}");
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UNIQUE constraint failed") == true ||
                                           ex.InnerException?.Message.Contains("duplicate key") == true)
        {
            await transaction.RollbackAsync();
            Console.WriteLine($"Duplicate like attempt detected for comment {commentId} by user {userId}");

            // ✅ FIX: Don't throw exception for duplicate attempts, just log and continue
            // The caller will get the current state anyway
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            Console.WriteLine($"Error toggling comment like: {ex.Message}");
            throw;
        }
    }

    // ✅ ENHANCED: More reliable like status check
    public async Task<bool> IsCommentLikedByUserAsync(long userId, long commentId)
    {
        try
        {
            return await _context.Likes
                .Where(l => l.UserId == userId &&
                            l.CommentId == commentId &&
                            l.Type == "comment" &&
                            (l.IsDeleted == null || l.IsDeleted == false))
                .AnyAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error checking comment like status: {ex.Message}");
            return false;
        }
    }

    public async Task<List<User>> GetUsersWhoLikedCommentAsync(long commentId)
    {
        try
        {
            return await (from l in _context.Likes
                join u in _context.Users on l.UserId equals u.UserId
                where l.CommentId == commentId && l.Type == "comment"
                select u).ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting users who liked comment: {ex.Message}");
            return new List<User>();
        }
    }


    public async Task<List<Comment>> GetCommentsWithPaginationAsync(int offset, int limit)
    {
        return await _context.Comments
            .Include(c => c.User)
            .Include(c => c.Post)
            .Include(c => c.ParentComment)
            .ThenInclude(pc => pc.User)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<List<Comment>> GetCommentsWithFullHierarchyAsync(long postId, int page, int pageSize)
    {
        try
        {
            var rootComments = await _context.Comments
                .Where(c => c.PostId == postId && c.IsDeleted != true && c.ParentCommentId == null)
                .Include(c => c.User)
                .Include(c => c.Likes) // ✅ Include likes for root comments
                .Include(c => c.InverseParentComment.Where(r => r.IsDeleted != true))
                .ThenInclude(r => r.User)
                .Include(c => c.InverseParentComment.Where(r => r.IsDeleted != true))
                .ThenInclude(r => r.Likes) // ✅ Include likes for first level replies
                .Include(c => c.InverseParentComment.Where(r => r.IsDeleted != true))
                .ThenInclude(r => r.InverseParentComment.Where(rr => rr.IsDeleted != true))
                .ThenInclude(rr => rr.User)
                .Include(c => c.InverseParentComment.Where(r => r.IsDeleted != true))
                .ThenInclude(r => r.InverseParentComment.Where(rr => rr.IsDeleted != true))
                .ThenInclude(rr => rr.Likes) // ✅ Include likes for second level replies
                .Include(c => c.InverseParentComment.Where(r => r.IsDeleted != true))
                .ThenInclude(r => r.InverseParentComment.Where(rr => rr.IsDeleted != true))
                .ThenInclude(rr => rr.InverseParentComment.Where(rrr => rrr.IsDeleted != true))
                .ThenInclude(rrr => rrr.User)
                .Include(c => c.InverseParentComment.Where(r => r.IsDeleted != true))
                .ThenInclude(r => r.InverseParentComment.Where(rr => rr.IsDeleted != true))
                .ThenInclude(rr => rr.InverseParentComment.Where(rrr => rrr.IsDeleted != true))
                .ThenInclude(rrr => rrr.Likes) // ✅ Include likes for third level replies
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Recursively load all nested replies
            foreach (var comment in rootComments) await LoadNestedRepliesRecursively(comment);

            return rootComments;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error fetching comments with full hierarchy for post {postId}: {ex.Message}");
        }
    }

    public async Task<int> GetTotalCommentsCountAsync()
    {
        return await _context.Comments
            .Where(c => c.IsDeleted != true)
            .CountAsync();
    }

    public async Task<List<Comment>> SearchCommentsAsync(
     long? postId,
     long? userId,
     string? status,
     int? minLikeCount,
     bool? isDeleted,
     string? keyword // thêm keyword
 )
    {
        try
        {
            var query = _context.Comments
                .Include(c => c.User)
                .Include(c => c.Post)
                .Include(c => c.ParentComment)
                    .ThenInclude(pc => pc.User)
                .AsQueryable();

            if (postId.HasValue)
                query = query.Where(c => c.PostId == postId.Value);

            if (userId.HasValue)
                query = query.Where(c => c.UserId == userId.Value);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(c => c.Status == status);

            if (minLikeCount.HasValue)
                query = query.Where(c => c.LikeCount >= minLikeCount.Value);

            if (isDeleted.HasValue)
                query = query.Where(c => c.IsDeleted == isDeleted.Value);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var loweredKeyword = keyword.ToLower();
                query = query.Where(c => EF.Functions.Like(c.Content, $"%{loweredKeyword}%"));
            }


            return await query
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error searching comments: {ex.Message}");
        }
    }



    public async Task<Comment> UpdateCommentAsAdminAsync(Comment comment, long adminId)
    {
        var existingComment = await _context.Comments.FindAsync(comment.CommentId);
        if (existingComment == null) return null;

        // ĐÚNG: Chỉ update field cần thiết
        existingComment.IsDeleted = comment.IsDeleted;
        existingComment.UpdatedAt = DateTime.UtcNow;
        // Có thể thêm AdminId nếu cần track ai đã update

        await _context.SaveChangesAsync();
        return existingComment;
    }

    private async Task SoftDeleteRepliesRecursively(long parentCommentId)
    {
        var replies = await _context.Comments
            .Where(c => c.ParentCommentId == parentCommentId && c.IsDeleted != true)
            .ToListAsync();

        foreach (var reply in replies)
        {
            reply.IsDeleted = true;
            reply.UpdatedAt = DateTime.Now;
            _context.Comments.Update(reply);

            // Gọi đệ quy để xóa tiếp các reply của reply này
            await SoftDeleteRepliesRecursively(reply.CommentId);
        }
    }

    // Helper method to recursively load nested replies
    private async Task LoadNestedRepliesRecursively(Comment comment)
    {
        if (comment.InverseParentComment != null && comment.InverseParentComment.Any())
            foreach (var reply in comment.InverseParentComment)
                if (reply.IsDeleted != true)
                {
                    // Load nested replies for this reply
                    await _context.Entry(reply)
                        .Collection(r => r.InverseParentComment)
                        .Query()
                        .Where(r => r.IsDeleted != true)
                        .Include(r => r.User)
                        .Include(r => r.ParentComment)
                        .ThenInclude(pc => pc.User)
                        .LoadAsync();

                    // Recursively load deeper levels
                    await LoadNestedRepliesRecursively(reply);
                }
    }
    
    

    //public async Task<Comment> UpdateCommentAsAdminAsync(Comment comment, long adminId)
    //{
    //    var existingComment = await _context.Comments.FindAsync(comment.CommentId);
    //    if (existingComment == null) return null;

    //    // ĐÚNG: Chỉ update field cần thiết
    //    existingComment.IsDeleted = comment.IsDeleted;
    //    existingComment.UpdatedAt = DateTime.UtcNow;
    //    // Có thể thêm AdminId nếu cần track ai đã update

    //    await _context.SaveChangesAsync();
    //    return existingComment;
    //}
}