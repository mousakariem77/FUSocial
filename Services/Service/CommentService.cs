using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;

    public CommentService(ICommentRepository commentRepository)
    {
        _commentRepository = commentRepository;
    }

    public async Task<Comment> GetCommentByIdService(long commentId)
    {
        try
        {
            var comment = await _commentRepository.GetCommentByIDAsync(commentId);
            return comment;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi lấy comment bằng Id! {e.Message}");
        }
    }

    public async Task<Comment> AddCommentService(Comment comment)
    {
        try
        {
            // Đảm bảo các trường bắt buộc đều có giá trị
            if (comment.PostId <= 0)
                throw new ArgumentException("PostId phải là số nguyên dương");

            if (string.IsNullOrWhiteSpace(comment.Content))
                throw new ArgumentException("Nội dung bình luận không được để trống");

            if (comment.UserId <= 0)
                throw new ArgumentException("UserId phải là số nguyên dương");

            // Đảm bảo các trường ngày tháng, trạng thái đều có giá trị
            comment.CreatedAt = comment.CreatedAt ?? DateTime.UtcNow;
            comment.UpdatedAt = comment.UpdatedAt ?? DateTime.UtcNow;
            comment.Status = comment.Status ?? "active";
            comment.LikeCount = comment.LikeCount ?? 0;
            comment.IsDeleted = comment.IsDeleted ?? false;

            Console.WriteLine($"Bắt đầu thêm comment: PostId={comment.PostId}, UserId={comment.UserId}");

            var addedComment = await _commentRepository.AddCommentAsync(comment);

            if (addedComment == null)
            {
                Console.WriteLine("Thêm comment thất bại: Repository trả về null");
                throw new Exception("Không thể thêm bình luận - Repository trả về null");
            }

            Console.WriteLine($"Đã thêm comment thành công: CommentId={addedComment.CommentId}");

            return addedComment;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Lỗi khi thêm comment: {e.Message}");
            throw new Exception($"Lỗi khi thêm comment! {e.Message}");
        }
    }

    public async Task DeleteCommentService(long commentId)
    {
        try
        {
            await _commentRepository.DeleteCommentAsync(commentId);
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi xóa comment! {e.Message}");
        }
    }

    public async Task<Comment> UpdateCommentService(Comment comment)
    {
        try
        {
            var updatedComment = await _commentRepository.UpdateCommentAsync(comment);
            return updatedComment;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi cập nhật comment! {e.Message}");
        }
    }

    public async Task<List<Comment>> GetAllCommentsService()
    {
        try
        {
            var comments = await _commentRepository.GetCommentsListAsync();
            return comments;
        }
        catch (Exception e)
        {
            throw new Exception($"Lõi khi lấy danh sách comment! {e.Message}");
        }
    }

    public async Task<List<Comment>> GetCommentsByPostIdService(long postId, int page, int pageSize)
    {
        try
        {
            var comments = await _commentRepository.GetCommentsByPostIdAsync(postId, page, pageSize);
            return comments;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi lấy bình luận theo bài viết! {e.Message}");
        }
    }

    public async Task ToggleLikeCommentService(long userId, long commentId)
    {
        try
        {
            await _commentRepository.ToggleLikeCommentAsync(userId, commentId);
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi like/unlike comment! {e.Message}");
        }
    }

    public async Task<bool> IsCommentLikedByUserService(long userId, long commentId)
    {
        try
        {
            return await _commentRepository.IsCommentLikedByUserAsync(userId, commentId);
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi kiểm tra trạng thái like comment! {e.Message}");
        }
    }

    public async Task<List<User>> GetUsersWhoLikedCommentService(long commentId)
    {
        try
        {
            return await _commentRepository.GetUsersWhoLikedCommentAsync(commentId);
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi lấy danh sách người like comment! {e.Message}");
        }
    }

    public async Task<List<Comment>> GetCommentsWithPaginationService(int offset, int limit)
    {
        try
        {
            var comments = await _commentRepository.GetCommentsWithPaginationAsync(offset, limit);
            return comments;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi phân trang danh sách Comment! {e.Message}");
        }
    }

    public async Task<int> GetTotalCommentsCountService()
    {
        try
        {
            var totalCount = await _commentRepository.GetTotalCommentsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi đếm tổng số Comment! {e.Message}");
        }
    }

    public async Task<List<Comment>> GetRepliesByParentIdService(long parentCommentId)
    {
        try
        {
            var replies = await _commentRepository.GetRepliesByParentIdAsync(parentCommentId);
            return replies;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi lấy phản hồi từ comment cha! {e.Message}");
        }
    }

    public async Task<List<Comment>> GetCommentsWithFullHierarchyService(long postId, int page, int pageSize)
    {
        try
        {
            var comments = await _commentRepository.GetCommentsWithFullHierarchyAsync(postId, page, pageSize);
            return comments;
        }
        catch (Exception e)
        {
            throw new Exception($"Lỗi khi lấy comment với cấu trúc phân cấp đầy đủ! {e.Message}");
        }
    }

    public async Task<List<Comment>> SearchCommentsAsync(
        long? postId,
        long? userId,
        string? status,
        int? minLikeCount,
        bool? isDeleted,
        string? keyword 
    )
    {
        try
        {
            var result = await _commentRepository.SearchCommentsAsync(
                postId, userId, status, minLikeCount, isDeleted, keyword
            );
            return result;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while searching comments in service: {e.Message}");
        }
    }


    public async Task<Comment?> UpdateCommentAsAdminService(Comment comment, long adminId)
    {
        // Gọi xuống repository để xử lý logic cập nhật
        return await _commentRepository.UpdateCommentAsAdminAsync(comment, adminId);
    }
}