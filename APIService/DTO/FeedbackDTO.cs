namespace APIService.DTO;

public class FeedbackDTO
{
    public long FeedbackId { get; set; }
    public long EventId { get; set; }
    public long? UserId { get; set; }
    public string UserName { get; set; }
    public string UserAvatar { get; set; }
    public int? Rating { get; set; }
    public string Comment { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string EventName { get; set; }

    // Admin info
    public bool IsAdminReply { get; set; }
    public string AdminName { get; set; }
    public DateTime? AdminReplyAt { get; set; }
}