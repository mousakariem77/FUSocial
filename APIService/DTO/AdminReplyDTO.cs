namespace APIService.DTO;

public class AdminReplyDTO
{
    public string ReplyComment { get; set; }

    public long EventId { get; set; }
    public long? ReplyToUserId { get; set; }
}