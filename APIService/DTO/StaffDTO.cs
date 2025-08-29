using System.Text.Json.Serialization;

namespace APIService.DTO;

public class StaffDTO
{
    public long AdminId { get; set; }
    public string FullName { get; set; }
    public string Username { get; set; }
    public string? Password { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? ProfilePicture { get; set; }
    public string Gender { get; set; }
    public string Location { get; set; }
    public string Role { get; set; }
    public string Permissions { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    [JsonIgnore] public IFormFile? File { get; set; }
}