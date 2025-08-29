namespace ClientService.DTO;

public class UserActivityStatsDTO
{
    public long UserId { get; set; }
    public string FullName { get; set; }
    public string Email { get; set; }
    public int PostCount { get; set; }
    public int DocumentCount { get; set; }
    public int LikeCount { get; set; } // optional
    public int CommentCount { get; set; } // optional

    public int TotalInteraction => PostCount + DocumentCount + LikeCount + CommentCount;
}