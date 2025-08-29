using Models;

namespace Services.IService;

public interface ICommentService
{
    Task<Comment> GetCommentByIdService(long commentId);
    Task<Comment> AddCommentService(Comment comment);
    Task DeleteCommentService(long commentId);
    Task<Comment> UpdateCommentService(Comment comment);
    Task<List<Comment>> GetAllCommentsService();
    Task<List<Comment>> GetCommentsByPostIdService(long postId, int page, int pageSize);

    Task<List<Comment>> GetRepliesByParentIdService(long parentCommentId);
    Task ToggleLikeCommentService(long userId, long commentId);
    Task<bool> IsCommentLikedByUserService(long userId, long commentId);
    Task<List<User>> GetUsersWhoLikedCommentService(long commentId);
    Task<List<Comment>> GetCommentsWithPaginationService(int offset, int limit);
    Task<int> GetTotalCommentsCountService();
    Task<List<Comment>> GetCommentsWithFullHierarchyService(long postId, int page, int pageSize);

    Task<List<Comment>> SearchCommentsAsync(
        long? postId,
        long? userId,
        string? status,
        int? minLikeCount,
        bool? isDeleted,
        string? keyword
    );

    Task<Comment?> UpdateCommentAsAdminService(Comment updatedComment, long adminId);
}