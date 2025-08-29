using Models;

namespace Repository.IRepository;

public interface ICommentRepository
{
    Task<List<Comment>> GetCommentsListAsync();
    Task<Comment> GetCommentByIDAsync(long commentId);
    Task<Comment> AddCommentAsync(Comment comment);
    Task DeleteCommentAsync(long commentId);
    Task<Comment> UpdateCommentAsync(Comment comment);
    Task<List<Comment>> GetCommentsByPostIdAsync(long postId, int page, int pageSize);
    Task<List<Comment>> GetRepliesByParentIdAsync(long parentCommentId);
    Task ToggleLikeCommentAsync(long userId, long commentId);
    Task<bool> IsCommentLikedByUserAsync(long userId, long commentId);
    Task<List<User>> GetUsersWhoLikedCommentAsync(long commentId);
    Task<List<Comment>> GetCommentsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalCommentsCountAsync();
    Task<List<Comment>> GetCommentsWithFullHierarchyAsync(long postId, int page, int pageSize);

    Task<List<Comment>> SearchCommentsAsync(
    long? postId,
    long? userId,
    string? status,
    int? minLikeCount,
    bool? isDeleted,
    string? keyword 
   );
    Task<Comment?> UpdateCommentAsAdminAsync(Comment updatedComment, long adminId);
}