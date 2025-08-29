using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class PostService : IPostService
{
    private readonly ILogger<UserService> _logger;
    private readonly IPostRepository _postRepository;


    public PostService(IPostRepository postRepository, ILogger<UserService> logger)
    {
        _postRepository = postRepository;
        _logger = logger;
    }

    public async Task<List<Post>> GetListPostAsync()
    {
        return await _postRepository.GetListPostAsync();
    }

    public async Task<Post> GetPostByIdAsync(long postId)
    {
        return await _postRepository.GetPostByIdAsync(postId);
    }

    public async Task<Post> CreatePostAsync(Post post)
    {
        return await _postRepository.CreatePostAsync(post);
    }

    public async Task<Post> UpdatePostAsync(Post post)
    {
        return await _postRepository.UpdatePostAsync(post);
    }

    public async Task<bool> DeletePostAsync(long postId, long? currentUserId)
    {
        return await _postRepository.DeletePostAsync(postId, currentUserId);
    }

    public async Task ToggleLikePostAsync(long userId, long postId)
    {
        await _postRepository.ToggleLikePostAsync(userId, postId);
    }

    public async Task<List<User>> GetUsersWhoLikedPostAsync(long postId)
    {
        return await _postRepository.GetUsersWhoLikedPostAsync(postId);
    }

    public async Task<Post> GetOriginalPostAsync(long postId)
    {
        return await _postRepository.GetOriginalPostAsync(postId);
    }

    public async Task<List<Post>> GetPostsByUserIdAsync(long userId)
    {
        return await _postRepository.GetPostsByUserIdAsync(userId);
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
            return await _postRepository.SearchPostsByContentAsync(
                keyword,
                userId,
                groupId,
                minLikeCount,
                accessModifier,
                status,
                isDeleted
            );
        }
        catch (Exception e)
        {
            throw new Exception("Error in PostService while searching.", e);
        }
    }

    public async Task<List<Post>> GetPostsWithPaginationService(int offset, int limit)
    {
        try
        {
            var posts = await _postRepository.GetPostsWithPaginationAsync(offset, limit);
            return posts;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating post list! {e.Message}");
        }
    }

    public async Task<int> GetTotalPostsCountService()
    {
        try
        {
            var totalCount = await _postRepository.GetTotalPostsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total posts! {e.Message}");
        }
    }

    public async Task<List<Post>> GetPostsByGroupIdAsync(long groupId, int page = 1, int limit = 10)
    {
        try
        {
            var offset = (page - 1) * limit;
            return await _postRepository.GetPostsByGroupIdAsync(groupId, offset, limit);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while executing GetPostsByGroupIdAsync! {e.Message}");
        }
    }

    public async Task<int> GetPostsCountByGroupIdAsync(long groupId)
    {
        try
        {
            return await _postRepository.GetPostsCountByGroupIdAsync(groupId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while executing GetPostsCountByGroupIdAsync! {e.Message}");
        }
    }

    public async Task<List<Post>> GetPostsByUserIdWithPaginationAsync(long userId, int page = 1, int limit = 10)
    {
        try
        {
            var offset = (page - 1) * limit;
            return await _postRepository.GetPostsByUserIdWithPaginationAsync(userId, offset, limit);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting posts by user ID with pagination! {e.Message}");
        }
    }

    public async Task<int> GetPostsCountByUserIdAsync(long userId)
    {
        try
        {
            return await _postRepository.GetPostsCountByUserIdAsync(userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting posts by user ID! {e.Message}");
        }
    }

    public async Task<bool> SoftDeletePostAsAdminAsync(long postId, long adminId)
    {
        return await _postRepository.SoftDeletePostAsAdminAsync(postId, adminId);
    }

    public async Task<Post?> UpdatePostAsAdminAsync(Post post, long adminId)
    {
        // Gọi xuống repository để xử lý logic cập nhật
        return await _postRepository.UpdatePostAsAdminAsync(post, adminId);
    }

    public async Task<List<Post>> GetPostsWithAccessControlService(long? currentUserId = null)
    {
        try
        {
            return await _postRepository.GetPostsWithAccessControlAsync(currentUserId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while Posts With Access Control! {e.Message}");
        }
    }

    public async Task<List<Post>> GetPostsByUserIdWithAccessControlService(long userId, long? currentUserId, int offset,
        int limit)
    {
        try
        {
            return await _postRepository.GetPostsByUserIdWithAccessControlAsync(userId, currentUserId, offset, limit);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while Posts By UserId With AccessControl! {e.Message}");
        }
    }

    public async Task<Post> UpdatePostService(Post post)
    {
        try
        {
            _logger.LogInformation("Updating post with ID: {PostId}", post.PostId);
            var postUpdate = await _postRepository.UpdatePostAsync(post);
            _logger.LogInformation("User with ID: {UserId} updated successfully.", post.PostId);
            return postUpdate;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error occurred while updating user");
            throw;
        }
    }
}