using Models;

namespace APIService.DTO;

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
    public int CommentCount { get; set; }
    public int ShareCount { get; set; }

    public string? Status { get; set; }

    public long? SharedPostId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public List<string> ImageUrls { get; set; } = new();

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual Group? Group { get; set; }

    public virtual ICollection<Post> InverseSharedPost { get; set; } = new List<Post>();

    public virtual ICollection<Like> Likes { get; set; } = new List<Like>();

    public virtual ICollection<PostImage> PostImages { get; set; } = new List<PostImage>();

    public virtual ICollection<Save> Saves { get; set; } = new List<Save>();

    public virtual Post? SharedPost { get; set; }

    public virtual User User { get; set; } = null!;
}