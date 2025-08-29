namespace ClientService.DTO;

public class AdminEditPostDTO
{
    public long PostId { get; set; }
    public string? Content { get; set; }
    public string? CustomContent { get; set; }
    public string AccessModifier { get; set; } = "Public";

    public string? Status { get; set; }
}