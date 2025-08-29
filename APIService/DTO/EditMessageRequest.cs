namespace APIService.DTO;

public class EditMessageRequest
{
    public long MessageId { get; set; }
    public string NewContent { get; set; } = null!;
}