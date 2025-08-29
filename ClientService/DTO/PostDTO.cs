namespace ClientService.DTO;

public class PostDTO
{
    public long PostId { get; set; }

    public long UserId { get; set; }

    public long? GroupId { get; set; }

    public string? Content { get; set; }

    public string? CustomContent { get; set; }

    public string? MediaUrl { get; set; }

    public string? AccessModifier { get; set; }

    public int? LikeCount { get; set; }

    public string? Status { get; set; }

    public long? SharedPostId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public string? UserFullName { get; set; }

    public string? UserProfilePicture { get; set; }

    public string? UserEmail { get; set; }
    public int CommentCount { get; set; }
    public int ShareCount { get; set; }
    public List<string> ImageUrls { get; set; } = new();

    public UserDTO? User { get; set; }

    public bool IsLikedByCurrentUser { get; set; }


    public List<CommentBasicInfo> Comments { get; set; } = new();
}