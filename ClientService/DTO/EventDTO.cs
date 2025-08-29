namespace ClientService.DTO;

public class EventDTO
{
    public long EventId { get; set; }

    public long? UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Type { get; set; }

    public string? Description { get; set; }

    public string? Location { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string? MediaUrl { get; set; }

    public DateTime? CreateAt { get; set; }

    public long? CreateBy { get; set; }

    public long? CreateByAdminId { get; set; }

    public DateTime? UpdateAt { get; set; }

    public long? UpdateBy { get; set; }

    public long? UpdateByAdminId { get; set; }

    public string Status { get; set; } = "Pending";

    public bool IsDelete { get; set; } = false;

    public bool IsActive { get; set; } = false;

    // Creator information (computed from User or Admin)
    public string CreatorFullName { get; set; } = string.Empty;
    public string CreatorUsername { get; set; } = string.Empty;
    public string CreatorEmail { get; set; } = string.Empty;

    // SỬA: Thêm default value cho CreatorAvatar
    public string CreatorAvatar { get; set; } = string.Empty;

    public bool IsCreatedByAdmin { get; set; } = false;
    public string? CreatorProfilePicture { get; set; }

    public IFormFile? File { get; set; }

    public int ParticipantCount { get; set; } = 0;
    public List<EventMemberDTO> Participants { get; set; } = new();
    public double? AverageRating { get; set; }
}