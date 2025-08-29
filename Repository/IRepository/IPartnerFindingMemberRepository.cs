using Models;

namespace Repository.IRepository;

public interface IPartnerFindingMemberRepository
{
    Task<PartnerFindingPostMember> CreatePartnerFindingMemberAsync(PartnerFindingPostMember partnerFindingPostMember);

    Task<List<PartnerFindingPostMember>> CreateListPartnerFindingMemberAsync(List<PartnerFindingPostMember> listMember);

    Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberAsync();

    Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberByPostIdAsync(long findingPostId);

    Task<PartnerFindingPostMember> GetPartnerFindingMemberByPostIdAsync(long findingPostId);

    Task DeletePartnerFindingMemberAsync(long findingPostId, long userId);

    Task DeletePartnerFindingMemberByPostIdAsync(long findingPostId);

    Task<PartnerFindingPostMember> UpdateRolePartnerFindingMemberByPostIdAsync(long findingPostId, long userId,
        string role);

    Task<PartnerFindingPostMember> UpdateStatusPartnerFindingMemberByPostIdAsync(long findingPostId, long userId,
        string status);
}