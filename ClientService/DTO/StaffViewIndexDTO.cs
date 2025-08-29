namespace ClientService.DTO;

public class StaffViewIndexDTO
{
    public List<StaffDTO> ListStaffs { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }

    public AdminDTO AdminDTO { get; set; } = new();

    // Filters
    public string? Keyword { get; set; }
    public bool? IsDeleted { get; set; }
    public string? Gender { get; set; }
    public string? Role { get; set; }
    public DateOnly? DateOfBirth { get; set; }
}