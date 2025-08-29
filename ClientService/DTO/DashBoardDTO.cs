namespace ClientService.DTO;

public class DashBoardDTO
{
    public List<UserDTO> Users { get; set; } = new();
    public List<AdminDTO> Staffs { get; set; } = new();
    public List<GroupDTO> Groups { get; set; } = new();
    public List<GroupMemberDTO> GroupMembers { get; set; } = new();
    public List<PostDTO> Posts { get; set; } = new();
    public List<EventDTO> Events { get; set; } = new();
    public List<ReportDTO> Reports { get; set; } = new();

    public List<PartnerFindingPostDTO> PartnerFindingPosts { get; set; } = new();

    public List<DocumentDTO> Documents { get; set; } = new();
    public List<int> MonthlyUserRegistrations { get; set; }
    public int StudentCount { get; set; }
    public int AlumniCount { get; set; }
    public int PostsThisMonthCount { get; set; }
    public List<int> MonthlyPostCounts { get; set; }
    public List<int> MonthlyPartnerPostCounts { get; set; }
    public List<int> MonthlyDocumentCounts { get; set; }
    public List<int> MonthlyGroupCounts { get; set; }
    public Dictionary<string, int> FileTypeStatistics { get; set; }
    public int GroupsThisMonthCount { get; set; }
    public int DocumentsThisMonthCount { get; set; }
    public int PartnersThisMonthCount { get; set; }
    public int EventsThisMonthCount { get; set; }
    public Dictionary<long, int> UserReportCounts { get; set; }
    public List<int> MonthlyEventParticipantCounts { get; set; } = new();
    public List<EventDTO> MostPopularEvents { get; set; } = new();
    public List<UserActivityStatsDTO> TopActiveUsers { get; set; } = new();
    public List<DailyOnlineStatDTO> DailyOnlineStats { get; set; } = new();
    public List<PostDTO> MostPopularPosts { get; set; } = new();
    public List<PartnerFindingPostDTO> MostPopularPartnerPosts { get; set; } = new();
    public Dictionary<string, int> ReportedMemberGroupCounts { get; set; } = new();
    public List<ActiveGroupStatDTO> MostActiveGroups { get; set; } = new();
    public List<GroupStatDTO> TopGroupsByMembers { get; set; } = new();
    public List<GroupStatDTO> TopReportedGroups { get; set; } = new();
    public Dictionary<string, int> SubjectDocumentStats { get; set; } = new();
    public List<EventDTO> NewestEvents { get; set; } = new();
    public List<EventDTO> UpcomingEvents { get; set; } = new();
}