namespace ClientService.DTO;

public class GroupDTO
{
    public long GroupId { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public string? PrivacyLevel { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public IFormFile? File { get; set; }
    public string? MediaUrl { get; set; }
}