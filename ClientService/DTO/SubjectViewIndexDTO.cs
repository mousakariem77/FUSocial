namespace ClientService.DTO;

public class SubjectViewIndexDTO
{
    public List<SubjectDTO> ListSubjects { get; set; } = new();
    public List<MajorDTO> ListMajors { get; set; } = new();
    public List<SemesterDTO> ListSemesters { get; set; } = new();
    public PaginationDTO? Pagination { get; set; }
    public int UserId { get; set; }
    public SubjectDTO SubjectDTO { get; set; } = new();
}