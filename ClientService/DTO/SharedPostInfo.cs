namespace ClientService.DTO;

public class SharedPostInfo
{
    public long PostId { get; set; }
    public long UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string MediaUrl { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public DateTime CreatedAt { get; set; }

    public EventDTO? Event { get; set; } = new();
    public DocumentDTO? Document { get; set; } = new();
}