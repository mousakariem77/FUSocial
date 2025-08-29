namespace ClientService.DTO;

public class PartnerFindingStatisticsDTO
{
    public long PartnerFindingPostMemberId { get; set; }
    public long PartnerFindingPostId { get; set; }
    public long UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }


    public int PartnersThisMonthCount { get; set; }
    public int ReportedPostsCount { get; set; }
    public List<MonthlyPostStatDTO> MonthlyStats { get; set; } = new();
    public List<UserPostStatDTO> TopUsers { get; set; } = new();
    public List<PopularPostDTO> PopularPosts { get; set; } = new();

    public List<PartnerFindingPostDTO> PartnerFindingPosts { get; set; } = new();
}