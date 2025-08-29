namespace ClientService.DTO;

public class UserDTO
{
    public long UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public bool? IsAlumni { get; set; }

    public string? ProfilePicture { get; set; }

    public string? CoverPicture { get; set; }

    public string? StudentId { get; set; }

    public long? CampusId { get; set; }

    public DateTime? LoginAt { get; set; }

    public DateTime? LogoutAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? addfr { get; set; }

    public bool isUser { get; set; }

    public List<FriendDTO>? FriendList { get; set; }

    public bool? IsDeleted { get; set; }
    public long? CurrentUserId { get; set; }

    public List<UserDTO>? FriendRequests { get; set; }

    public bool IsFriend { get; set; } = false;
    public string FriendStatus { get; set; } = "None"; // "None", "Accepted", "Pending", "Blocked"
    public bool IsCurrentUser { get; set; } = false; // Để ẩn button friend với chính mình
}