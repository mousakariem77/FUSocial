namespace APIService.DTO;

public class CreateFeedbackDTO
{
    public long EventId { get; set; }


    public int Rating { get; set; }


    public string Comment { get; set; }
}