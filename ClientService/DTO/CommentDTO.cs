namespace ClientService.DTO;

public class CommentDTO
{
    public long CommentId { get; set; }
    public long PostId { get; set; }
    public long UserId { get; set; }
    public long? ParentCommentId { get; set; }
    public string? Content { get; set; }
    public int? LikeCount { get; set; }
    public DateTime? CreatedAt { get; set; }
    public bool? IsDeleted { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
}