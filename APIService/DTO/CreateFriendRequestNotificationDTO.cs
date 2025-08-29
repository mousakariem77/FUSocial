namespace APIService.DTO;

public class CreateFriendRequestNotificationDTO
{
    public int SenderId { get; set; }
    public int ReceiverId { get; set; }
    public string SenderName { get; set; } = string.Empty;
}