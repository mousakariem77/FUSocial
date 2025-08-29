using Models;

namespace Repository.IRepository;

public interface IPartnerFindingRepository
{
    Task<PartnerFindingPost> CreatePartnerFindingPostAsync(PartnerFindingPost partnerFindingPost);

    Task<PartnerFindingPost> GetPartnerFindingPostByIdAsync(long partnerFindingPostId);

    Task<List<PartnerFindingPost>> GetAllPartnerFindingPostsAsync();

    Task<PartnerFindingPost> UpdatePartnerFindingPostAsync(PartnerFindingPost partnerFindingPost);

    Task DeletePartnerFindingPostAsync(long partnerFindingPostId);

    Task<List<PartnerFindingPost>> GetPartnerFindingPostsByUserAsync(long userId);

    Task<List<PartnerFindingPost>> GetPartnerFindingPostsByStatusAsync(string status);
    Task<List<PartnerFindingPost>> GetPartnerFindingPostsWithPaginationAsync(int offset, int limit);
    Task<int> GetTotalPartnerFindingPostsCountAsync();
    Task<bool> UpdatePartnerFindingPostStatusAsync(long partnerFindingPostId, string status);

    Task<List<PartnerFindingPost>>
        GetPartnerFindingPostsByUserIdWithPaginationAsync(long userId, int offset, int limit);

    Task<int> GetPartnerFindingPostsCountByUserIdAsync(long userId);
    Task<PartnerFindingPost?> UpdatePartnerFindingPostAsAdminAsync(PartnerFindingPost updatedPost, long adminId);

    Task<List<PartnerFindingPost>> SearchPartnerFindingPostsAsync(
        string? requirementsKeyword,
        string? status,
        long? createdBy,
        bool? isDeleted);
}