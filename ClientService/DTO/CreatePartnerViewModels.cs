namespace ClientService.DTO;

public class CreatePartnerViewModels
{
    public PartnerFindingPostDTO PartnerPost { get; set; }
    public List<UserDTO> Users { get; set; } = new();
    public UserDTO User { get; set; } = new();
    public List<CampusDTO> Campus { get; set; } = new();
    public List<MajorDTO> Major { get; set; } = new();
}