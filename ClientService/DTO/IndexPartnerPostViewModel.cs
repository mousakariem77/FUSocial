namespace ClientService.DTO;

public class IndexPartnerPostViewModel
{
    public long userId { get; set; }
    public List<PartnerFindingPostDTO> Post { get; set; }
    public List<UserDTO> Users { get; set; }
    public List<CampusDTO> Campus { get; set; }
    public List<MajorDTO> Major { get; set; }
}