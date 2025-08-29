namespace ClientService.DTO;

public class EditStaffDTO
{
    public int AdminId { get; set; }
    public string FullName { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string Gender { get; set; }
    public string Location { get; set; }
    public string? ProfilePicture { get; set; }
    public string Role { get; set; }
    public string Permissions { get; set; }
    public bool IsActive { get; set; }
    public IFormFile? File { get; set; }
}