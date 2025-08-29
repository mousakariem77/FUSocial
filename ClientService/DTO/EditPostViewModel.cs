namespace ClientService.DTO;

// ViewModel đặc biệt cho Form sửa bài viết
public class EditPostViewModel
{
    public long PostId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string AccessModifier { get; set; } = "Public";
    public bool IsShare { get; set; }
}