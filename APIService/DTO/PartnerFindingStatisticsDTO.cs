namespace APIService.DTO;

public class PartnerFindingStatisticsDTO
{
    public List<PartnerFindingPostDTO> PartnerFindingPosts { get; set; } = new();
    public int PartnersThisMonthCount { get; set; }
    public int ReportedPostsCount { get; set; }
    public List<MonthlyPostStatDTO> MonthlyStats { get; set; } = new();
    public List<UserPostStatDTO> TopUsers { get; set; } = new();
    public List<PopularPostDTO> PopularPosts { get; set; } = new();
}