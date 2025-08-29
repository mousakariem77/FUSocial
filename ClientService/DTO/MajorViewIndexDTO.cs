namespace ClientService.DTO;

public class MajorViewIndexDTO
{
    public List<MajorDTO> ListMajors { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
    public MajorDTO MajorDTO { get; set; } = new();
}