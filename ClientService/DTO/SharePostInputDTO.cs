namespace ClientService.DTO;

public class SharePostInputDTO
{
    public long OriginalPostId { get; set; }
    public string CustomContent { get; set; } = string.Empty;
    public string AccessModifier { get; set; } = "Public";
}