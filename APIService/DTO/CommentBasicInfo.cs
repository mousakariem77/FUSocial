namespace APIService.DTO;

public class CommentBasicInfo
{
    public long CommentId { get; set; }
    public string Content { get; set; }

    public long UserId { get; set; }

    //public string UserFullName { get; set; }
    //public string UserProfilePicture { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsOwner { get; set; }
    public bool? IsDeleted { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public long PostId { get; set; }

    public int? LikeCount { get; set; }

    public string? Status { get; set; }

    public bool IsLikedByCurrentUser { get; set; }

    // NEW: Reply support fields
    public long? ParentCommentId { get; set; }
    public int ThreadId { get; set; }
    public string? ParentCommentContent { get; set; }
    public string? ParentCommentUserName { get; set; }

    // NEW: Nested replies for hierarchical display
    public List<CommentBasicInfo> Replies { get; set; } = new();

    // NEW: Helper properties
    public bool IsReply => ParentCommentId.HasValue;
    public bool HasReplies => Replies.Any();
    public int ReplyCount => Replies.Count;
    public bool HasMentions { get; set; }
}