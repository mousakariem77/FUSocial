namespace ClientService.DTO;

public class SemesterViewIndexDTO
{
    public List<SemesterDTO> ListSemesters { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
    public SemesterDTO SemesterDTO { get; set; } = new();
}