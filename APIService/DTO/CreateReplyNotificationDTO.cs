namespace APIService.DTO;

public class CreateReplyNotificationDTO
{
    public long ActorUserId { get; set; }
    public string ActorUserName { get; set; }
    public long ParentCommentOwnerUserId { get; set; }
    public long PostId { get; set; }
    public string ReplyContent { get; set; }
}