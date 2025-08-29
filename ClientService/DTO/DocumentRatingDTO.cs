namespace ClientService.DTO;

public class DocumentRatingDTO
{
    public int RatingId { get; set; }

    public Guid DocumentId { get; set; }

    public long UserId { get; set; }

    public int Rating { get; set; }

    public DateTime RatedAt { get; set; }

    public double? Average { get; set; }
}