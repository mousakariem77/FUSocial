namespace ClientService.DTO;

public class CommentWithRepliesDTO
{
    public long CommentId { get; set; }
    public long PostId { get; set; }
    public string Content { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long? ParentCommentId { get; set; }
    public int ThreadId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsOwner { get; set; }
    public bool IsLikedByCurrentUser { get; set; }
    public int LikeCount { get; set; }
    public string? ParentCommentContent { get; set; }
    public string? ParentCommentUserName { get; set; }
    public List<CommentWithRepliesDTO> Replies { get; set; } = new();
    public int ReplyCount { get; set; }
}