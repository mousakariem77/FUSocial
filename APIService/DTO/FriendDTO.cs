using Models;

namespace APIService.DTO;

public class FriendDTO
{
    public long FriendId { get; set; }
    public long UserId1 { get; set; }
    public long UserId2 { get; set; }
    public string? Status { get; set; }
    public DateTime? CreatedAt { get; set; }
    public User UserId1Navigation { get; set; } = null!;

    public User UserId2Navigation { get; set; } = null!;
}