namespace APIService.DTO;

public class GroupMemberDTO
{
    public long GroupMemberId { get; set; }

    public long GroupId { get; set; }

    public long UserId { get; set; }

    public DateTime? JoinedAt { get; set; }

    public string? Role { get; set; }

    public bool? IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }
    public string Status { get; set; } = "Approved";
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public DateTime? RequestedAt { get; set; } // Alias cho JoinedAt khi status = pending
}