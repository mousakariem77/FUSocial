namespace ClientService.DTO;

public class EditAdminPostDTO
{
    public long PostId { get; set; }
    public string? Content { get; set; }
    public string? CustomContent { get; set; }
    public string AccessModifier { get; set; } = "Public";
    public bool? IsDeleted { get; set; }
    public string? Status { get; set; }
    public bool IsShare { get; set; }
}