namespace ClientService.DTO;

public class ReportViewModel
{
    public long ReportId { get; set; }
    public long ReporterId { get; set; }
    public Guid DocumentId { get; set; }
    public string ReporterName { get; set; }
    public string ReporterProfilePicture { get; set; }

    // Target information
    public string TargetType { get; set; }
    public long TargetId { get; set; }
    public long? GroupId { get; set; }

    public string Reason { get; set; }
    public string Status { get; set; }
    public long? HandlerId { get; set; }
    public string HandlerName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Content-specific information (for UI display)
    public string TargetContent { get; set; } // Generic content field
    public string TargetOwnerName { get; set; } // Name of the owner of the reported content
}