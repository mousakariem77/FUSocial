namespace ClientService.Models;

public class User
{
    public int UserId { get; set; }

    public string FullName { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }

    public string Email { get; set; }

    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public bool IsAlumni { get; set; }

    public string? ProfilePicture { get; set; }

    public string? CoverPicture { get; set; }

    public DateTime LoginAt { get; set; }

    public DateTime LogoutAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public bool IsDeleted { get; set; }
}