namespace ClientService.DTO;

public class AdminReplyDTO
{
    public long EventId { get; set; }
    public string ReplyComment { get; set; }
    public long? ReplyToUserId { get; set; }
}