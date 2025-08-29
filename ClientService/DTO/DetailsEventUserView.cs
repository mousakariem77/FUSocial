namespace ClientService.DTO;

public class DetailsEventUserView
{
    public EventDTO Event { get; set; } = new();
    public List<EventDTO> ListEvent { get; set; } = new();
    public List<EventMemberDTO> Participants { get; set; } = new();
    public int ParticipantCount { get; set; }

    // Feedback related properties
    public List<FeedbackDTO> Feedbacks { get; set; } = new();
    public int FeedbackCount { get; set; }
    public double AverageRating { get; set; }
    public bool UserCanProvideFeedback { get; set; }
    public bool UserHasProvidedFeedback { get; set; }
}