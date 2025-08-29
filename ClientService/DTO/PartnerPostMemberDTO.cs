namespace ClientService.DTO;

public class PartnerPostMemberDTO
{
    public long PartnerFindingPostMemberId { get; set; }

    public long PartnerFindingPostId { get; set; }

    public long UserId { get; set; }

    public string? Role { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}