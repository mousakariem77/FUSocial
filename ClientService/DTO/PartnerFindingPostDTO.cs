using System.ComponentModel.DataAnnotations;

namespace ClientService.DTO;

public class PartnerFindingPostDTO
{
    public long PartnerFindingPostId { get; set; }

    public long? CampusId { get; set; }

    public long? MajorId { get; set; }

    public long CreatedBy { get; set; }

    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 200 characters")]
    public string Title { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
    public string? Description { get; set; }

    [StringLength(1000, ErrorMessage = "Requirements cannot exceed 1000 characters")]
    public string? Requirements { get; set; }

    [StringLength(50, ErrorMessage = "Status cannot exceed 50 characters")]
    [RegularExpression("^(Active|Closed|Completed|Cancelled)$",
        ErrorMessage = "Status must be: Active, Closed, Completed, or Cancelled")]
    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public List<PartnerPostMemberDTO> PartnerPostMembers { get; set; } = new();

    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string? CampusName { get; set; }
    public string? MajorName { get; set; }
}