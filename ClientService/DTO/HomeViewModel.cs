namespace ClientService.DTO;

public class HomeViewModel
{
    public UserDTO User { get; set; } = new();
    public List<PostViewModel> Posts { get; set; } = new();
    public List<UserDTO> birthDayFriend { get; set; } = new();
}