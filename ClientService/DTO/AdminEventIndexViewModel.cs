namespace ClientService.DTO;

public class AdminEventIndexViewModel
{
    public List<EventDTO> PendingEvents { get; set; }
    public PaginationDTO PendingPagination { get; set; }

    public List<EventDTO> ApprovedEvents { get; set; }
    public PaginationDTO ApprovedPagination { get; set; }

    public List<EventDTO> RejectedEvents { get; set; }
    public PaginationDTO RejectedPagination { get; set; }
}