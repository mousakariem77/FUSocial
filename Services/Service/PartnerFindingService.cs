using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Repository.Repository;
using Services.IService;

namespace Services.Service;

public class PartnerFindingService : IPartnerFindingService
{
    private readonly ILogger<PartnerFindingService> _logger;
    private readonly IPartnerFindingMemberRepository _partnerFindingMemberRepository;
    private readonly IPartnerFindingRepository _partnerFindingRepository;
    private readonly ISmtpService _smtpService;
    private readonly IUserService _userService;

    public PartnerFindingService(
        IPartnerFindingRepository partnerFindingRepository,
        ILogger<PartnerFindingService> logger,
        IPartnerFindingMemberRepository partnerFindingMemberRepository,
        IUserService userService,
        ISmtpService smtpService
    )
    {
        _partnerFindingRepository = partnerFindingRepository;
        _logger = logger;
        _partnerFindingMemberRepository = partnerFindingMemberRepository;
        _userService = userService;
        _smtpService = smtpService;
    }

    public async Task<PartnerFindingPost> CreatePartnerFindingPostService(PartnerFindingPost partnerFindingPost,
        List<PartnerFindingPostMember> partnerFindingPostMembers)
    {
        try
        {
            var createdPost = await _partnerFindingRepository.CreatePartnerFindingPostAsync(partnerFindingPost);
            _logger.LogInformation("Created PartnerFindingPost with ID {PostId}", createdPost.PartnerFindingPostId);

            if (partnerFindingPostMembers != null && partnerFindingPostMembers.Count > 0)
            {
                foreach (var member in partnerFindingPostMembers)
                    member.PartnerFindingPostId = createdPost.PartnerFindingPostId;
                await _partnerFindingMemberRepository.CreateListPartnerFindingMemberAsync(partnerFindingPostMembers);
                _logger.LogInformation("Created {MemberCount} PartnerFindingPostMembers for Post ID {PostId}",
                    partnerFindingPostMembers.Count, createdPost.PartnerFindingPostId);

                await SendPartnerFindingNotificationEmail(createdPost, partnerFindingPostMembers);
            }

            return createdPost;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating PartnerFindingPost");
            throw;
        }
    }

    public async Task<PartnerFindingPost> GetPartnerFindingPostByIdService(long partnerFindingPostId)
    {
        try
        {
            var result = await _partnerFindingRepository.GetPartnerFindingPostByIdAsync(partnerFindingPostId);
            _logger.LogInformation("Retrieved PartnerFindingPost with ID {PostId}", partnerFindingPostId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving PartnerFindingPost with ID {PostId}", partnerFindingPostId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPost>> GetAllPartnerFindingPostsService()
    {
        try
        {
            var result = await _partnerFindingRepository.GetAllPartnerFindingPostsAsync();
            _logger.LogInformation("Retrieved all PartnerFindingPosts");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving all PartnerFindingPosts");
            throw;
        }
    }

    public async Task<PartnerFindingPost> UpdatePartnerFindingPostService(PartnerFindingPost partnerFindingPost)
    {
        try
        {
            var result = await _partnerFindingRepository.UpdatePartnerFindingPostAsync(partnerFindingPost);
            _logger.LogInformation("Updated PartnerFindingPost with ID {PostId}", result.PartnerFindingPostId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating PartnerFindingPost with ID {PostId}",
                partnerFindingPost?.PartnerFindingPostId);
            throw;
        }
    }

    public async Task DeletePartnerFindingPostService(long partnerFindingPostId)
    {
        try
        {
            await _partnerFindingRepository.DeletePartnerFindingPostAsync(partnerFindingPostId);
            _logger.LogInformation("Deleted PartnerFindingPost with ID {PostId}", partnerFindingPostId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting PartnerFindingPost with ID {PostId}", partnerFindingPostId);
            throw;
        }
    }

    // Methods bổ sung từ Repository
    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserService(long userId)
    {
        try
        {
            var result = await _partnerFindingRepository.GetPartnerFindingPostsByUserAsync(userId);
            _logger.LogInformation("Retrieved {PostCount} PartnerFindingPosts for user {UserId}", result.Count, userId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving PartnerFindingPosts for user {UserId}", userId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsByStatusService(string status)
    {
        try
        {
            var result = await _partnerFindingRepository.GetPartnerFindingPostsByStatusAsync(status);
            _logger.LogInformation("Retrieved {PostCount} PartnerFindingPosts with status {Status}", result.Count,
                status);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving PartnerFindingPosts with status {Status}", status);
            throw;
        }
    }

    public async Task<bool> UpdatePartnerFindingPostStatusService(long partnerFindingPostId, string status)
    {
        try
        {
            var result =
                await _partnerFindingRepository.UpdatePartnerFindingPostStatusAsync(partnerFindingPostId, status);

            if (result)
                _logger.LogInformation("Updated status of PartnerFindingPost {PostId} to {Status}",
                    partnerFindingPostId, status);
            else
                _logger.LogWarning("Failed to update status of PartnerFindingPost {PostId} - post not found",
                    partnerFindingPostId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating status of PartnerFindingPost {PostId} to {Status}",
                partnerFindingPostId, status);
            throw;
        }
    }

    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsWithPaginationService(int offset, int limit)
    {
        try
        {
            var partnerFindingPosts =
                await _partnerFindingRepository.GetPartnerFindingPostsWithPaginationAsync(offset, limit);
            return partnerFindingPosts;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while paginating PartnerFindingPost list! {e.Message}");
        }
    }

    public async Task<int> GetTotalPartnerFindingPostsCountService()
    {
        try
        {
            var totalCount = await _partnerFindingRepository.GetTotalPartnerFindingPostsCountAsync();
            return totalCount;
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting total PartnerFindingPosts! {e.Message}");
        }
    }


    public async Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserIdWithPaginationAsync(long userId,
        int page = 1, int limit = 10)
    {
        try
        {
            var offset = (page - 1) * limit;
            return await _partnerFindingRepository.GetPartnerFindingPostsByUserIdWithPaginationAsync(userId, offset,
                limit);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while getting partner finding posts by user ID with pagination! {e.Message}");
        }
    }

    public async Task<int> GetPartnerFindingPostsCountByUserIdAsync(long userId)
    {
        try
        {
            return await _partnerFindingRepository.GetPartnerFindingPostsCountByUserIdAsync(userId);
        }
        catch (Exception e)
        {
            throw new Exception($"Error while counting partner finding posts by user ID! {e.Message}");
        }
    }

    public async Task<List<PartnerFindingPost>> SearchPartnerFindingPostsAsync(
        string? requirementsKeyword,
        string? status,
        long? createdBy,
        bool? isDeleted)
    {
        try
        {
            _logger.LogInformation(
                "Searching PartnerFindingPost with requirements: Keyword={Keyword}, Status={Status}, CreatedBy={CreatedBy}, IsDeleted={IsDeleted}",
                requirementsKeyword, status, createdBy, isDeleted);

            var result = await _partnerFindingRepository.SearchPartnerFindingPostsAsync(
                requirementsKeyword,
                status,
                createdBy,
                isDeleted
            );

            _logger.LogInformation("Found {Count} matching posts", result.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while searching PartnerFindingPost");
            throw;
        }
    }

    private async Task SendPartnerFindingNotificationEmail(PartnerFindingPost post,
        List<PartnerFindingPostMember> members)
    {
        try
        {
            var memberEmails = new List<string>();
            foreach (var member in members)
                try
                {
                    var user = await _userService.GetUserByIdService(member.UserId);
                    if (user != null && !string.IsNullOrWhiteSpace(user.Email)) memberEmails.Add(user.Email);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Không thể lấy thông tin user {UserId} để gửi email", member.UserId);
                }

            if (memberEmails.Count == 0)
            {
                _logger.LogWarning("Không có email nào để gửi thông báo cho post {PostId}", post.PartnerFindingPostId);
                return;
            }

            var subject = "New Partner Finding Post / Bài đăng tìm partner mới";

            var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""utf-8"">
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #4CAF50; color: white; padding: 20px; text-align: center; border-radius: 5px 5px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
                    .post-info {{ background: white; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #4CAF50; }}
                    .requirements-box {{ background: #e8f5e8; padding: 15px; margin: 15px 0; border-radius: 5px; border-left: 4px solid #2196F3; }}
                    .footer {{ background: #333; color: white; padding: 15px; text-align: center; border-radius: 0 0 5px 5px; font-size: 12px; }}
                    .highlight {{ color: #4CAF50; font-weight: bold; }}
                    .status {{ display: inline-block; padding: 5px 10px; border-radius: 20px; font-size: 12px; font-weight: bold; }}
                    .status-active {{ background: #4CAF50; color: white; }}
                    .status-pending {{ background: #FF9800; color: white; }}
                    .status-completed {{ background: #2196F3; color: white; }}
                </style>
            </head>
            <body>
                <div class=""container"">
                    <div class=""header"">
                        <h1>🤝 New Partner Finding Post</h1>
                        <h2>🤝 Bài đăng tìm partner mới</h2>
                    </div>
                    
                    <div class=""content"">
                        <h3>Hello Team Members,</h3>
                        <p>A new partner finding post has been <span class=""highlight"">Created</span> and you are included as a member!</p>
                        
                        <h3>Xin chào các thành viên,</h3>
                        <p>Một bài đăng tìm thành mới đã được <span class=""highlight"">tạo</span> và bạn được thêm vào danh sách thành viên!</p>
                        
                        <div class=""post-info"">
                            <h4>📋 Post Details / Chi tiết bài đăng:</h4>   
                            <p><strong>Title / Tiêu đề:</strong> {post.Title ?? "N/A"}</p>
                            <p><strong>Description / Mô tả:</strong> {post.Description ?? "N/A"}</p>
                            <p><strong>Status / Trạng thái:</strong> {post.Status ?? "Active"}</p>
                            <p><strong>Created Date / Ngày tạo:</strong> {post.CreateAt:dd/MM/yyyy HH:mm}</p>
                        </div>
                        
                        {(string.IsNullOrWhiteSpace(post.Requirements) ? "" : $@"
                        <div class=""requirements-box"">
                            <h4>📝 Requirements / Yêu cầu:</h4>
                            <p>{post.Requirements}</p>
                        </div>")}
                        
                        <div class=""post-info"">
                            <h4>👥 Team Information / Thông tin nhóm:</h4>
                            <p><strong>Total Members / Tổng thành viên:</strong> {members.Count} người</p>
                        </div>
                        
                        <p><strong>🎯 What's next? / Tiếp theo làm gì?</strong><br>
                        Check the platform for more details and connect with your team members!<br>
                        Kiểm tra nền tảng để biết thêm chi tiết và kết nối với các thành viên nhóm!</p>
                        
                        <p>Good luck with your project!<br>
                        Chúc may mắn với dự án của bạn!</p>
                    </div>
                    
                    <div class=""footer"">
                        <p>Best regards / Trân trọng,<br>
                        Support Team / Đội ngũ Hỗ trợ<br>
                        📧 <a href=""mailto:fptunisocial@gmail.com"" style=""color: #fff;"">fptunisocial@gmail.com</a></p>
                    </div>
                </div>
            </body>
            </html>";

            await _smtpService.SendMailWithOptionsAsync(memberEmails, subject, body);

            _logger.LogInformation("Đã gửi email thông báo partner finding post {PostId} cho {EmailCount} members",
                post.PartnerFindingPostId, memberEmails.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi email thông báo partner finding post {PostId}",
                post.PartnerFindingPostId);
        }
    }

    public async Task<PartnerFindingPost?> UpdatePartnerFindingPostAsAdminService(PartnerFindingPost post, long adminId)
    {
        // Gọi xuống repository để xử lý logic cập nhật
        return await _partnerFindingRepository.UpdatePartnerFindingPostAsAdminAsync(post, adminId);
    }
}