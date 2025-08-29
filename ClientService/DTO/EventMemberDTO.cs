namespace ClientService.DTO;

public class EventMemberDTO
{
    public long EventMemberId { get; set; }
    public long? UserId { get; set; } // ✅ Thêm nullable
    public long? AdminId { get; set; } // ✅ Thêm nullable  
    public long EventId { get; set; }
    public string? Role { get; set; }
    public string? Status { get; set; }
    public DateTime? CreateAt { get; set; }
    public DateTime? UpdateAt { get; set; }
    public bool IsDelete { get; set; }
    public string? UserName { get; set; }
    public string? EventName { get; set; }
    public string? UserEmail { get; set; }
    public string? UserAvatar { get; set; }
    public string? MemberType { get; set; } // ✅ Thêm để phân biệt User/Admin
    public bool IsAdmin { get; set; } = false;
}