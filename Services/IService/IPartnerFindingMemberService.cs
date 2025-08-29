using Models;

namespace Services.IService;

public interface IPartnerFindingMemberService
{
    Task<PartnerFindingPostMember> CreatePartnerFindingMemberService(PartnerFindingPostMember partnerFindingPostMember);

    Task<List<PartnerFindingPostMember>> CreateListPartnerFindingMemberService(
        List<PartnerFindingPostMember> listMember);

    Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberService();

    Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberByPostIdService(long findingPostId);

    Task<PartnerFindingPostMember> GetPartnerFindingMemberByPostIdService(long findingPostId);

    Task DeletePartnerFindingMemberService(long findingPostId, long userId);

    Task DeletePartnerFindingMemberByPostIdService(long findingPostId);

    Task<PartnerFindingPostMember> UpdateRolePartnerFindingMemberByPostIdService(long findingPostId, long userId,
        string role);

    Task<PartnerFindingPostMember> UpdateStatusPartnerFindingMemberByPostIdService(long findingPostId, long userId,
        string status);

    Task<PartnerFindingPost> UpdatePartnerFindingPostWithMembersService(
        PartnerFindingPost partnerFindingPost,
        List<PartnerFindingPostMember> newMembers);
}