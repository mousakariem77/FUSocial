namespace ClientService.DTO;

public class GroupViewIndexDTO
{
    public List<GroupDTO> ListGroups { get; set; } = new();
    public List<GroupMemberDTO> ListGroupMembers { get; set; } = new();
    public int UserId { get; set; }
    public PaginationDTO? Pagination { get; set; }

    // ✅ Properties from GroupViewDetailDTO
    public UserViewModel? CurrentUser { get; set; }
    public bool HasPendingRequest { get; set; }

    // ✅ NEW: Track pending groups for current user
    public HashSet<long> UserPendingGroups { get; set; } = new();

    public string? SearchKeyword { get; set; }
}