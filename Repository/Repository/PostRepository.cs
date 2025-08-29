using Microsoft.EntityFrameworkCore;
using Models;
using Repository.IRepository;

namespace Repository.Repository;

public class PostRepository : IPostRepository
{
    private readonly FusContext _context;

    public PostRepository(FusContext context)
    {
        _context = context;
    }

    public async Task<List<Post>> GetListPostAsync()
    {
        try
        {
            var posts = await _context.Posts
                .Where(p => p.IsDeleted == false) // 👈 Thêm điều kiện lọc
                .Include(p => p.User)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .Include(p => p.PostImages)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.Document)
                .ThenInclude(d => d.User)
                .ToListAsync();

            return posts;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving posts: {ex.Message}");
            return new List<Post>();
        }
    }

    public async Task<List<Post>> GetPostsByUserIdWithPaginationAsync(long userId, int offset, int limit)
    {
        try
        {
            return await _context.Posts
                .Where(p => p.UserId == userId && (p.IsDeleted == null || p.IsDeleted == false))
                .Include(p => p.User)
                .Include(p => p.PostImages)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.User)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.Document)
                .ThenInclude(d => d.User)
                .Include(p => p.InverseSharedPost)
                .OrderByDescending(p => p.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving posts for user {userId} with pagination: {ex.Message}");
            return new List<Post>();
        }
    }


    public async Task<Post> GetPostByIdAsync(long postId)
    {
        try
        {
            return await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.User)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.Likes) // ✅ Include comment likes
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.ParentComment)
                .ThenInclude(pc => pc.User)
                .Include(p => p.PostImages)
                .Include(p => p.InverseSharedPost)
                .Include(p => p.Likes) // Post likes
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.Event)
                .ThenInclude(e => e.CreateByAdmin)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.Document)
                .ThenInclude(d => d.User)
                .Include(p => p.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.Event)
                .ThenInclude(e => e.CreateByAdmin)
                .Include(p => p.Document)
                .ThenInclude(d => d.User)
                .FirstOrDefaultAsync(p => p.PostId == postId /*&& (p.IsDeleted == null || p.IsDeleted == false)*/);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving post: {ex.Message}");
            return null;
        }
    }


    public async Task<Post> CreatePostAsync(Post post)
    {
        try
        {
            if (post == null)
                throw new ArgumentNullException(nameof(post));

            // Đảm bảo không có object cycles
            post.User = null;

            // Xử lý các navigation properties khác nếu cần
            if (post.GroupId.HasValue) post.Group = null;

            await _context.Posts.AddAsync(post);
            await _context.SaveChangesAsync();
            return post;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating post: {ex.Message}");
            Console.WriteLine($"Inner exception: {ex.InnerException?.Message}");
            return null;
        }
    }

    public async Task<Post> UpdatePostAsync(Post post)
    {
        try
        {
            var existingPost = await _context.Posts
                .FirstOrDefaultAsync(p => p.PostId == post.PostId);

            if (existingPost == null)
                return null;

            // Nếu là bài share, cập nhật CustomContent
            if (existingPost.SharedPostId.HasValue)
                existingPost.CustomContent = post.CustomContent;
            else
                existingPost.Content = post.Content;

            existingPost.AccessModifier = post.AccessModifier;
            existingPost.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return existingPost;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating post: {ex.Message}");
            throw;
        }
    }

    public async Task<Post> UpdatePostAsAdminAsync(Post post, long adminId)
    {
        var existingPost = await _context.Posts.FindAsync(post.PostId);
        if (existingPost == null) return null;

        // ĐÚNG: Chỉ update field cần thiết
        existingPost.IsDeleted = post.IsDeleted;
        existingPost.UpdatedAt = DateTime.UtcNow;
        // Có thể thêm AdminId nếu cần track ai đã update

        await _context.SaveChangesAsync();
        return existingPost;
    }

    public async Task<bool> DeletePostAsync(long postId, long? currentUserId = null)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var post = await _context.Posts
                .Include(p => p.Comments.Where(c => !c.IsDeleted.Value)) // Chỉ lấy comment chưa bị xóa
                .Include(p => p.Likes)
                .Include(p => p.PostImages)
                .Include(p => p.SharedPost)
                .FirstOrDefaultAsync(p => p.PostId == postId && !p.IsDeleted.Value);

            if (post == null)
                return false;

            // Nếu có currentUserId, kiểm tra quyền sở hữu
            if (currentUserId.HasValue && post.UserId != currentUserId.Value)
                return false;

            var deletedAt = DateTime.UtcNow;
            var deletedBy = currentUserId; // Null nếu là admin

            // Soft delete bài viết chính
            post.IsDeleted = true;
            post.UpdatedAt = deletedAt;
            post.DeletedBy = deletedBy;

            // Soft delete các comments
            if (post.Comments != null && post.Comments.Any())
                foreach (var comment in post.Comments.Where(c => !c.IsDeleted.Value))
                {
                    comment.IsDeleted = true;
                    comment.UpdatedAt = deletedAt;
                    comment.DeletedBy = deletedBy;
                }

            // Xóa cứng likes (vì likes thường không cần khôi phục)
            if (post.Likes != null && post.Likes.Any())
                _context.Likes.RemoveRange(post.Likes);

            // Soft delete các bài viết chia sẻ
            var sharedPosts = await _context.Posts
                .Where(p => p.SharedPostId == postId && (p.IsDeleted == null || p.IsDeleted == false))
                .ToListAsync();

            if (sharedPosts.Any())
                foreach (var sharedPost in sharedPosts)
                {
                    sharedPost.IsDeleted = true;
                    sharedPost.UpdatedAt = deletedAt;
                    sharedPost.DeletedBy = deletedBy;
                }

            // Soft delete reports (tùy chọn - có thể giữ để audit)
            var reports = await _context.Reports
                .Where(r => r.TargetType == "Post" && r.TargetId == postId && !r.IsDeleted.Value)
                .ToListAsync();

            if (reports.Any())
                foreach (var report in reports)
                {
                    report.IsDeleted = true;
                    report.UpdatedAt = deletedAt;
                    report.DeletedBy = deletedBy;
                }

            // Soft delete comment reports
            if (post.Comments != null && post.Comments.Any())
                foreach (var comment in post.Comments)
                {
                    var commentReports = await _context.Reports
                        .Where(r => r.TargetType == "Comment" && r.TargetId == comment.CommentId && !r.IsDeleted.Value)
                        .ToListAsync();

                    if (commentReports.Any())
                        foreach (var commentReport in commentReports)
                        {
                            commentReport.IsDeleted = true;
                            commentReport.UpdatedAt = deletedAt;
                            commentReport.DeletedBy = deletedBy;
                        }
                }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            // Log chi tiết hơn
            Console.WriteLine($"Error soft deleting post: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
            throw;
        }
    }

    public async Task ToggleLikePostAsync(long userId, long postId)
    {
        try
        {
            // 🆕 FIX: Thêm Type = "post" vào query để phân biệt với comment likes
            var like = await _context.Likes
                .SingleOrDefaultAsync(l => l.UserId == userId && l.PostId == postId && l.Type == "post");

            var post = await _context.Posts.FindAsync(postId);

            if (like != null)
            {
                // Unlike
                _context.Likes.Remove(like);
                if (post != null) post.LikeCount = Math.Max(0, (post.LikeCount ?? 0) - 1);
            }
            else
            {
                // Like - 🆕 FIX: Thêm Type = "post"
                like = new Like
                {
                    UserId = userId,
                    PostId = postId,
                    Type = "post", // 🆕 THÊM DÒNG NÀY
                    CreatedAt = DateTime.UtcNow.AddHours(7),
                    UpdatedAt = DateTime.UtcNow.AddHours(7)
                };
                await _context.Likes.AddAsync(like);
                if (post != null) post.LikeCount = (post.LikeCount ?? 0) + 1;
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error toggling like: {ex.Message}");
            throw;
        }
    }

    public async Task<List<User>> GetUsersWhoLikedPostAsync(long postId)
    {
        try
        {
            // 🆕 FIX: Thêm Type = "post" để chỉ lấy post likes
            return await (from l in _context.Likes
                join u in _context.Users on l.UserId equals u.UserId
                where l.PostId == postId && l.Type == "post" // 🆕 THÊM ĐIỀU KIỆN NÀY
                select u).ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting users who liked post: {ex.Message}");
            return new List<User>();
        }
    }

    public async Task<Post> GetOriginalPostAsync(long postId)
    {
        try
        {
            var post = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.PostImages)
                .Include(p => p.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.Event)
                .ThenInclude(e => e.CreateByAdmin)
                .Include(p => p.Document)
                .ThenInclude(d => d.User)
                .FirstOrDefaultAsync(p => p.PostId == postId 
                                          && p.IsDeleted == false
                                          && (p.User.IsDeleted == null || p.User.IsDeleted == false));

            if (post == null) return null;

            // 🆕 FIX: Traverse to find the ORIGINAL post (not just one level)
            var originalPost = post;
            var visitedPosts = new HashSet<long>(); // Prevent infinite loops

            while (originalPost != null && originalPost.SharedPostId.HasValue)
            {
                // Check for circular reference
                if (visitedPosts.Contains(originalPost.PostId))
                {
                    Console.WriteLine($"Circular reference detected in post chain starting from {postId}");
                    break;
                }

                visitedPosts.Add(originalPost.PostId);

                var nextPost = await _context.Posts
                    .Include(p => p.User)
                    .Include(p => p.PostImages)
                    .Include(p => p.Event)
                    .ThenInclude(e => e.User)
                    .Include(p => p.Event)
                    .ThenInclude(e => e.CreateByAdmin)
                    .Include(p => p.Document)
                    .ThenInclude(d => d.User)
                    .FirstOrDefaultAsync(p => p.PostId == originalPost.SharedPostId.Value && p.IsDeleted == false);

                if (nextPost == null)
                    break;

                originalPost = nextPost;
            }

            return originalPost;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving original post: {ex.Message}");
            return null;
        }
    }

    public async Task<List<Post>> GetPostsByUserIdAsync(long userId)
    {
        try
        {
            return await _context.Posts
                .Where(p => p.UserId == userId && (p.IsDeleted == null || p.IsDeleted == false))
                .Include(p => p.User)
                .Include(p => p.PostImages)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.User)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.InverseSharedPost)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving posts by user {userId}: {ex.Message}");
            return new List<Post>();
        }
    }

    public async Task<List<Post>> SearchPostsByContentAsync(
        string? keyword = null,
        long? userId = null,
        long? groupId = null,
        int? minLikeCount = null,
        string? accessModifier = null,
        string? status = null,
        bool? isDeleted = false
    )
    {
        try
        {
            var query = _context.Posts.AsQueryable();
            var user = _context.Users.AsQueryable();

            // Lọc theo IsDeleted (mặc định là false nếu không truyền)
            if (isDeleted.HasValue) query = query.Where(p => p.IsDeleted == isDeleted);
            if (isDeleted.HasValue) user = user.Where(p => p.IsDeleted == isDeleted);


            // Lọc theo Content chứa từ khóa
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(p =>
                    (p.Content != null && EF.Functions.Like(p.Content, $"%{keyword}%")) ||
                    (p.CustomContent != null && EF.Functions.Like(p.CustomContent, $"%{keyword}%")) ||
                    (p.User != null && EF.Functions.Like(p.User.FullName, $"%{keyword}%"))
                )
                .Include(p => p.User)
                .Include(p => p.PostImages)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                    .ThenInclude(c => c.User)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                    .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                    .ThenInclude(sp => sp.PostImages);
            }



            // Lọc theo UserId
            if (userId.HasValue) query = query.Where(p => p.UserId == userId.Value);

            // Lọc theo GroupId
            if (groupId.HasValue) query = query.Where(p => p.GroupId == groupId.Value);

            // Lọc theo LikeCount tối thiểu
            if (minLikeCount.HasValue) query = query.Where(p => p.LikeCount >= minLikeCount.Value);

            // Lọc theo AccessModifier
            if (!string.IsNullOrWhiteSpace(accessModifier))
                query = query.Where(p =>
                    p.AccessModifier != null &&
                    p.AccessModifier.ToLower() == accessModifier.ToLower());

            // Lọc theo Status
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(p =>
                    p.Status != null &&
                    p.Status.ToLower() == status.ToLower());

            return await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            throw new Exception("Lỗi khi tìm kiếm bài viết.", ex);
        }
    }


    public async Task<List<Post>> GetPostsWithPaginationAsync(int offset, int limit)
    {
        return await _context.Posts
            .Include(p => p.User)
            .Include(p => p.Comments.Where(c => c.IsDeleted != true))
            .Include(p => p.SharedPost)
            .ThenInclude(sp => sp.User)
            .Skip(offset)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetTotalPostsCountAsync()
    {
        return await _context.Posts
            //.Where(m => m.IsDeleted == false)  // Nếu cần lọc theo `IsDeleted`
            .CountAsync();
    }

    public async Task<List<Post>> GetPostsByGroupIdAsync(long groupId, int offset, int limit)
    {
        try
        {
            return await _context.Posts
                .Where(p => p.GroupId == groupId 
                            && (p.IsDeleted == null || p.IsDeleted == false)
                            && (p.User.IsDeleted == null || p.User.IsDeleted == false))
                .Include(p => p.User)
                .Include(p => p.PostImages)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.User)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.InverseSharedPost)
                .OrderByDescending(p => p.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving posts for group {groupId}: {ex.Message}");
            return new List<Post>();
        }
    }

    public async Task<int> GetPostsCountByGroupIdAsync(long groupId)
    {
        try
        {
            return await _context.Posts
                .Where(p => p.GroupId == groupId && (p.IsDeleted == null || p.IsDeleted == false))
                .CountAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting posts count for group {groupId}: {ex.Message}");
            return 0;
        }
    }

    public async Task<int> GetPostsCountByUserIdAsync(long userId)
    {
        try
        {
            return await _context.Posts
                .Where(p => p.UserId == userId && (p.IsDeleted == null || p.IsDeleted == false))
                .CountAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting posts count for user {userId}: {ex.Message}");
            return 0;
        }
    }

    public async Task<bool> SoftDeletePostAsAdminAsync(long postId, long adminId)
    {
        try
        {
            var post = await _context.Posts
                .FirstOrDefaultAsync(p =>
                    p.PostId == postId && (p.IsDeleted == null || p.IsDeleted == false)); // ✅ Đã sửa

            if (post == null)
                return false;

            post.IsDeleted = true;
            post.DeletedBy = adminId;
            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error soft deleting post by admin: {ex.Message}");
            return false;
        }
    }


    public async Task<List<Post>> GetPostsWithAccessControlAsync(long? currentUserId = null)
    {
        try
        {
            var query = _context.Posts
                .Where(p => p.IsDeleted == false 
                            && p.GroupId == null
                            && (p.User.IsDeleted == null || p.User.IsDeleted == false))
                .Include(p => p.User)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .Include(p => p.PostImages)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.Document)
                .ThenInclude(d => d.User)
                .AsQueryable();

            if (currentUserId.HasValue)
            {
                // ✅ Lấy danh sách friend IDs một lần
                var friendIds = await _context.Friends
                    .Where(f => (f.UserId1 == currentUserId.Value || f.UserId2 == currentUserId.Value)
                                && f.Status == "Accepted")
                    .Select(f => f.UserId1 == currentUserId.Value ? f.UserId2 : f.UserId1)
                    .ToListAsync();

                query = query.Where(p =>
                    // Public posts
                    p.AccessModifier == "Public" ||
                    // Own private posts
                    (p.AccessModifier == "Private" && p.UserId == currentUserId.Value) ||
                    // Friends posts
                    (p.AccessModifier == "Friends" &&
                     (p.UserId == currentUserId.Value || friendIds.Contains(p.UserId)))
                );
            }
            else
            {
                query = query.Where(p => p.AccessModifier == "Public");
            }

            var posts = await query
                .OrderByDescending(p => p.CreatedAt)
                .Take(100)
                .ToListAsync();

            // 🆕 NEW: Filter shared posts based on original post privacy
            if (currentUserId.HasValue)
            {
                var filteredPosts = new List<Post>();
                var friendIds = await _context.Friends
                    .Where(f => (f.UserId1 == currentUserId.Value || f.UserId2 == currentUserId.Value)
                                && f.Status == "Accepted")
                    .Select(f => f.UserId1 == currentUserId.Value ? f.UserId2 : f.UserId1)
                    .ToListAsync();

                foreach (var post in posts)
                    // Nếu là bài share
                    if (post.SharedPostId.HasValue && post.SharedPost != null)
                    {
                        var originalPost = post.SharedPost;
                        if (originalPost.GroupId != null)
                            // Bài gốc thuộc group → ẩn bài share
                            continue;

                        // Kiểm tra quyền xem bài gốc
                        var canViewOriginal = originalPost.AccessModifier == "Public" ||
                                              (originalPost.AccessModifier == "Private" &&
                                               originalPost.UserId == currentUserId.Value) ||
                                              (originalPost.AccessModifier == "Friends" &&
                                               (originalPost.UserId == currentUserId.Value ||
                                                friendIds.Contains(originalPost.UserId)));

                        if (canViewOriginal) filteredPosts.Add(post);
                        // Nếu không có quyền xem bài gốc thì ẩn bài share
                    }
                    else
                    {
                        // Bài post thường, đã được filter ở query
                        filteredPosts.Add(post);
                    }

                return filteredPosts;
            }

            // Anonymous user - chỉ filter shared posts có original post Public
            return posts.Where(p => !p.SharedPostId.HasValue ||
                                    (p.SharedPost != null && p.SharedPost.AccessModifier == "Public"))
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving posts with access control: {ex.Message}");
            return new List<Post>();
        }
    }

    public async Task<List<Post>> GetPostsByUserIdWithAccessControlAsync(long userId, long? currentUserId, int offset,
        int limit)
    {
        try
        {
            var query = _context.Posts
                .Where(p => p.UserId == userId
                            && (p.IsDeleted == null || p.IsDeleted == false)
                            && p.GroupId == null
                            && (p.User.IsDeleted == null || p.User.IsDeleted == false))
                .Include(p => p.User)
                .Include(p => p.PostImages)
                .Include(p => p.Comments.Where(c => c.IsDeleted != true))
                .ThenInclude(c => c.User)
                .Include(p => p.Likes)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.User)
                .Include(p => p.SharedPost)
                .ThenInclude(sp => sp.PostImages)
                .Include(p => p.Event)
                .ThenInclude(e => e.User)
                .Include(p => p.Document)
                .ThenInclude(d => d.User)
                .Include(p => p.InverseSharedPost)
                .AsQueryable();

            // Access control cho bài posts của user
            if (currentUserId != userId)
            {
                if (currentUserId.HasValue)
                {
                    var isFriend = await _context.Friends
                        .AnyAsync(f => ((f.UserId1 == currentUserId.Value && f.UserId2 == userId) ||
                                        (f.UserId1 == userId && f.UserId2 == currentUserId.Value))
                                       && f.Status == "Accepted");

                    if (isFriend)
                        query = query.Where(p => p.AccessModifier == "Public" || p.AccessModifier == "Friends");
                    else
                        query = query.Where(p => p.AccessModifier == "Public");
                }
                else
                {
                    query = query.Where(p => p.AccessModifier == "Public");
                }
            }

            var posts = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();

            // 🆕 NEW: Filter shared posts based on original post privacy
            if (currentUserId.HasValue)
            {
                var filteredPosts = new List<Post>();
                var friendIds = await _context.Friends
                    .Where(f => (f.UserId1 == currentUserId.Value || f.UserId2 == currentUserId.Value)
                                && f.Status == "Accepted")
                    .Select(f => f.UserId1 == currentUserId.Value ? f.UserId2 : f.UserId1)
                    .ToListAsync();

                foreach (var post in posts)
                    // Nếu là bài share
                    if (post.SharedPostId.HasValue && post.SharedPost != null)
                    {
                        var originalPost = post.SharedPost;
                        if (originalPost.GroupId != null)
                            // Bài gốc thuộc group → ẩn bài share
                            continue;

                        // Kiểm tra quyền xem bài gốc
                        var canViewOriginal = originalPost.AccessModifier == "Public" ||
                                              (originalPost.AccessModifier == "Private" &&
                                               originalPost.UserId == currentUserId.Value) ||
                                              (originalPost.AccessModifier == "Friends" &&
                                               (originalPost.UserId == currentUserId.Value ||
                                                friendIds.Contains(originalPost.UserId)));

                        if (canViewOriginal) filteredPosts.Add(post);
                        // Nếu không có quyền xem bài gốc thì ẩn bài share
                    }
                    else
                    {
                        // Bài post thường
                        filteredPosts.Add(post);
                    }

                return filteredPosts;
            }

            // Anonymous user - chỉ show shared posts có original post Public
            return posts.Where(p => !p.SharedPostId.HasValue ||
                                    (p.SharedPost != null && p.SharedPost.AccessModifier == "Public"))
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving posts for user {userId} with access control: {ex.Message}");
            return new List<Post>();
        }
    }
}