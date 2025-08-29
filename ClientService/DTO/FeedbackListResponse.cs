namespace ClientService.DTO;

public class FeedbackListResponse
{
    public List<FeedbackDTO> Feedbacks { get; set; }
    public int AverageRating { get; set; }
    public int TotalFeedbacks { get; set; }
    public Dictionary<int, int> RatingDistribution { get; set; }
}