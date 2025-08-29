namespace ClientService.DTO;

public class UserViewIndexDTO
{
    public List<UserDTO> ListUsers { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }

    // Filters
    public string? Keyword { get; set; }
    public bool? IsDeleted { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public long? Campus { get; set; }
    public List<CampusDTO> ListCampuses { get; set; } = new();
}