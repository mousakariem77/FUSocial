namespace ClientService.DTO;

public class UserProfileViewModel
{
    public UserDTO User { get; set; }
    public List<PostViewModel> Posts { get; set; }
    public List<CampusDTO> Campus { get; set; }
    public List<FriendDTO> MyFriend { get; set; }
    public int CurrentUserId { get; set; }
    public int PostsCount => Posts?.Count ?? 0;
    public bool IsCurrentUser => User?.isUser ?? false;
}