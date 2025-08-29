namespace ClientService.DTO;

// ViewModel đặc biệt cho Form tạo bài viết
public class CreatePostViewModel
{
    public string Content { get; set; } = string.Empty;
    public string AccessModifier { get; set; } = "Public";

    public long? GroupId { get; set; }

    public List<IFormFile>? Images { get; set; }
}