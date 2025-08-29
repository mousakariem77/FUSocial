namespace ClientService.DTO;

public class GroupViewDetailDTO
{
    public GroupDTO Group { get; set; } = new();
    public List<GroupMemberDTO> Members { get; set; } = new();
    public List<GroupMemberDTO> PendingRequests { get; set; } = new();
    public UserViewModel CurrentUser { get; set; } = new();
    public int UserId { get; set; }
    public List<PostViewModel> Posts { get; set; } = new();
    public List<GroupDTO> surgetGroup { get; set; } = new();

    public bool IsMember { get; set; }
    public bool IsAdmin { get; set; }
    public bool CanViewContent { get; set; }
    public bool CanCreatePost { get; set; }
    public bool NeedsToJoin { get; set; }
    public bool HasPendingRequest { get; set; }
    public bool? IsDeleted { get; set; }

}