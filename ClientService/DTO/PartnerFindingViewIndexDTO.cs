namespace ClientService.DTO;

public class PartnerFindingViewIndexDTO
{
    public List<PartnerFindingPostDTO> ListPartnerFindingPosts { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
}