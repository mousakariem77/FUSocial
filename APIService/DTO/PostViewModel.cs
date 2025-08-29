namespace APIService.DTO;

public class PostViewModel
{
    public long PostId { get; set; }
    public long UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;

    public long? GroupId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CustomContent { get; set; } = string.Empty;
    public string MediaUrl { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public string AccessModifier { get; set; } = string.Empty;

    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public int ShareCount { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }
    public long? SharedPostId { get; set; }
    public SharedPostInfo? OriginalPost { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<CommentBasicInfo> Comments { get; set; } = new();
    public bool IsOwner { get; set; }
    public bool IsLikedByCurrentUser { get; set; }
    public string? Status { get; set; }

    public EventDTO? Event { get; set; } = new();
    public DocumentDTO? Document { get; set; } = new();
}