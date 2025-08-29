namespace APIService.DTO;

public class AddMessageRequest
{
    public long MessageId { get; set; }
    public long SenderId { get; set; }
    public long ReceiverId { get; set; }
    public string Content { get; set; }
    public long? GroupId { get; set; }
    public bool? IsGroupMessage { get; set; }
    public long? ReplyToMessageId { get; set; }
}

public class AddMessageGroupDTO
{
    public long MessageId { get; set; }
    public long SenderId { get; set; }
    public string Content { get; set; }
    public long GroupId { get; set; }
    public bool IsGroupMessage { get; set; }
    public long? ReplyToMessageId { get; set; }
}