namespace ClientService.DTO;

public class DocumentViewIndexDTO
{
    public List<DocumentDTO> ListDocuments { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }
}