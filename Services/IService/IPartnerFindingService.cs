using Models;

namespace Services.IService;

public interface IPartnerFindingService
{
    Task<PartnerFindingPost> CreatePartnerFindingPostService(PartnerFindingPost partnerFindingPost,
        List<PartnerFindingPostMember> partnerFindingPostMembers);

    Task<PartnerFindingPost> GetPartnerFindingPostByIdService(long partnerFindingPostId);

    Task<List<PartnerFindingPost>> GetAllPartnerFindingPostsService();

    Task<PartnerFindingPost> UpdatePartnerFindingPostService(PartnerFindingPost partnerFindingPost);

    Task DeletePartnerFindingPostService(long partnerFindingPostId);

    Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserService(long userId);

    Task<List<PartnerFindingPost>> GetPartnerFindingPostsByStatusService(string status);

    Task<bool> UpdatePartnerFindingPostStatusService(long partnerFindingPostId, string status);
    Task<List<PartnerFindingPost>> GetPartnerFindingPostsWithPaginationService(int offset, int limit);
    Task<int> GetTotalPartnerFindingPostsCountService();

    Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserIdWithPaginationAsync(long userId, int page = 1,
        int limit = 10);

    Task<int> GetPartnerFindingPostsCountByUserIdAsync(long userId);
    Task<PartnerFindingPost?> UpdatePartnerFindingPostAsAdminService(PartnerFindingPost updatedPost, long adminId);

    Task<List<PartnerFindingPost>> SearchPartnerFindingPostsAsync(
        string? requirementsKeyword,
        string? status,
        long? createdBy,
        bool? isDeleted);
}