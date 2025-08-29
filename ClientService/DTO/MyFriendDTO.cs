namespace ClientService.DTO;

public class MyFriendDTO
{
    public MyFriendDTO(long userId, string fullName, string avatar, bool isOnline = false)
    {
        userID = userId;
        FullName = fullName;
        Avatar = avatar;
        IsOnline = isOnline;
    }

    public MyFriendDTO()
    {
    }

    public long userID { get; set; }

    public string FullName { get; set; }

    public string Avatar { get; set; }

    public bool IsOnline { get; set; }
}