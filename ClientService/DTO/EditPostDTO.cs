namespace ClientService.DTO;

public class EditPostDTO
{
    public long PostId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string AccessModifier { get; set; } = "Public";
    public bool IsShare { get; set; }
    public bool? IsDeleted { get; set; }
}