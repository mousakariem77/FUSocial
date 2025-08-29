namespace ClientService.DTO;

public class CampusViewIndexDTO
{
    public List<CampusDTO> ListCampuses { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
    public CampusDTO CampusDTO { get; set; } = new();
}