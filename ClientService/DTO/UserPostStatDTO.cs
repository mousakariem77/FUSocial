namespace ClientService.DTO;

public class UserPostStatDTO
{
    public long UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public int PostCount { get; set; }
    public int TotalLikes { get; set; }
    public int TotalComments { get; set; }
}