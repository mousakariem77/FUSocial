namespace ClientService.DTO;

public class PartnerFindingViewDetailModel
{
    public PartnerFindingPostDTO PartnerFindingPost { get; set; }

    public List<UserDTO> Users { get; set; }

    public int CurrentUserID { get; set; }

    public RequestJoinPartnerDTO RequestJoinPartner { get; set; }
}