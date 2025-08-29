namespace ClientService.DTO;

public class UserViewModel
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ProfilePicture { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}