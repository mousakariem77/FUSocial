namespace ClientService.DTO;

public class DailyOnlineStatDTO
{
    public DateTime Date { get; set; }
    public int OnlineUserCount { get; set; }
    public int PostCount { get; set; }
    public int DocumentCount { get; set; }
    public int ReportCount { get; set; }
}