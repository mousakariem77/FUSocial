namespace APIService.DTO;

public class PartnerFindingPostDTO
{
    public long PartnerFindingPostId { get; set; }

    public long? CampusId { get; set; }

    public long? MajorId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? Requirements { get; set; }

    public long CreatedBy { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string? CampusName { get; set; }
    public string? MajorName { get; set; }

    public List<PartnerPostMemberDTO> PartnerPostMembers { get; set; } = null!;
}