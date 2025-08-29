namespace ClientService.DTO;

public class EventProposalDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Type { get; set; }
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public IFormFile? File { get; set; }
    public string? MediaUrl { get; set; }
}