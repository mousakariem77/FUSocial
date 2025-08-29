namespace ClientService.DTO;

public class EditUserDTO
{
    public long UserId { get; set; }
    public long? CampusId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public bool? IsAlumni { get; set; }

    public string? ProfilePicture { get; set; }

    public string? CoverPicture { get; set; }

    public string? StudentId { get; set; }

    public DateTime? LoginAt { get; set; }

    public DateTime? LogoutAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }
    public string CampusName { get; set; }
}