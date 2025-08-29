namespace APIService.DTO;

public class EventParticipantResponseDTO
{
    public long EventMemberId { get; set; }
    public long UserId { get; set; }
    public long EventId { get; set; }
    public string Role { get; set; } = "Member";
    public string Status { get; set; } = "Confirmed";
    public DateTime RegisteredAt { get; set; }

    // Clear, non-conflicting property names
    public string FullName { get; set; } = "Unknown User";
    public string Email { get; set; } = "";
    public string Avatar { get; set; } = "/img/avatar.jpg";
}