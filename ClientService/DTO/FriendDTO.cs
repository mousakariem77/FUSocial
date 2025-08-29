namespace ClientService.DTO;

public class FriendDTO
{
    public long FriendId { get; set; }
    public long UserId1 { get; set; }
    public long UserId2 { get; set; }
    public string? Status { get; set; }
    public DateTime? CreatedAt { get; set; }
    public UserDTO UserId1Navigation { get; set; } = null!;
    public UserDTO UserId2Navigation { get; set; } = null!;
}