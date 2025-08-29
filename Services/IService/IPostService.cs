using Models;

namespace Services.IService;

public interface IPostService
{
    Task<List<Post>> GetListPostAsync();
    Task<Post> GetPostByIdAsync(long postId);
    Task<Post> CreatePostAsync(Post post);
    Task<Post> UpdatePostAsync(Post post);
    Task<bool> DeletePostAsync(long postId, long? currentUserId);
    Task ToggleLikePostAsync(long userId, long postId);
    Task<List<User>> GetUsersWhoLikedPostAsync(long postId);
    Task<Post> GetOriginalPostAsync(long postId);
    Task<List<Post>> GetPostsByUserIdAsync(long userId);

    Task<List<Post>> SearchPostsByContentAsync(
        string? keyword = null,
        long? userId = null,
        long? groupId = null,
        int? minLikeCount = null,
        string? accessModifier = null,
        string? status = null,
        bool? isDeleted = false
    );

    Task<List<Post>> GetPostsWithPaginationService(int offset, int limit);
    Task<int> GetTotalPostsCountService();

    Task<List<Post>> GetPostsByGroupIdAsync(long groupId, int page = 1, int limit = 10);
    Task<int> GetPostsCountByGroupIdAsync(long groupId);

    Task<List<Post>> GetPostsByUserIdWithPaginationAsync(long userId, int page = 1, int limit = 10);
    Task<int> GetPostsCountByUserIdAsync(long userId);

    Task<bool> SoftDeletePostAsAdminAsync(long postId, long adminId);

    Task<Post?> UpdatePostAsAdminAsync(Post post, long adminId);

    Task<Post> UpdatePostService(Post post);
    Task<List<Post>> GetPostsWithAccessControlService(long? currentUserId = null);
    Task<List<Post>> GetPostsByUserIdWithAccessControlService(long userId, long? currentUserId, int offset, int limit);
}