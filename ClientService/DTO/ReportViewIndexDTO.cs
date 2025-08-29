namespace ClientService.DTO;

public class ReportViewIndexDTO
{
    public List<ReportDTO> ListReports { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
}