namespace APIService.DTO;

public class CreateActivityNotificationDTO
{
    public int ActorUserId { get; set; } // Người thực hiện hành động
    public int TargetUserId { get; set; } // Người nhận notification  
    public long PostId { get; set; } // ID của post
    public string ActorUserName { get; set; } // Tên người thực hiện
    public string ActionType { get; set; }
}