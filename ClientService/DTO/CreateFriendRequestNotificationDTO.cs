namespace ClientService.DTO;

public class CreateFriendRequestNotificationDTO
{
    public int SenderUserId { get; set; }
    public string SenderUserName { get; set; }
    public int ReceiverUserId { get; set; }
}