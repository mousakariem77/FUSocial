namespace ClientService.DTO;

public class DocumentListViewModel
{
    public List<DocumentDTO> Documents { get; set; }
    public long? SubjectId { get; set; }
}