namespace ClientService.DTO;

public class DocumentAverageRatingDTO
{
    public double AverageRating { get; set; }

    public double TotalRatings { get; set; }
    public List<DocumentRatingDTO> Ratings { get; set; }
}