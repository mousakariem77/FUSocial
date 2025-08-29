namespace APIService.DTO;

public class NotificationDTO
{
    public long NotificationId { get; set; }
    public long UserId { get; set; }
    public string? Message { get; set; }
    public bool? IsRead { get; set; }
    public string Type { get; set; } = null!;
    public long? ReferenceId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public long? DeletedBy { get; set; }
    public bool? IsDeleted { get; set; }
    public string TimeAgo { get; set; }
    public string NotificationIcon { get; set; }
    public string NotificationColor { get; set; }
}