namespace APIService.DTO;

public class CreateCommentNotificationDTO
{
    public long ActorUserId { get; set; }
    public string ActorUserName { get; set; }
    public long PostOwnerUserId { get; set; }
    public long PostId { get; set; }
    public string CommentContent { get; set; }
}