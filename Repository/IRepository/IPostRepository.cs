using Models;

namespace Repository.IRepository;

public interface IPostRepository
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

    Task<List<Post>> GetPostsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalPostsCountAsync();

    Task<List<Post>> GetPostsByGroupIdAsync(long groupId, int offset, int limit);
    Task<int> GetPostsCountByGroupIdAsync(long groupId);
    Task<List<Post>> GetPostsByUserIdWithPaginationAsync(long userId, int offset, int limit);
    Task<int> GetPostsCountByUserIdAsync(long userId);

    Task<bool> SoftDeletePostAsAdminAsync(long postId, long adminId);

    Task<Post?> UpdatePostAsAdminAsync(Post updatedPost, long adminId);

    Task<List<Post>> GetPostsWithAccessControlAsync(long? currentUserId = null);
    Task<List<Post>> GetPostsByUserIdWithAccessControlAsync(long userId, long? currentUserId, int offset, int limit);
}