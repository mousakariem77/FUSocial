namespace ClientService.DTO;

public class ReportBasicInfo
{
    public long ReportId { get; set; }
    public string TargetType { get; set; }
    public long TargetId { get; set; }

    public Guid DocumentId { get; set; }
    public string Reason { get; set; }
    public string Status { get; set; }
    public long ReporterId { get; set; }
    public string ReporterFullName { get; set; }
    public long? HandlerId { get; set; }
    public string HandlerFullName { get; set; }
    public long? GroupId { get; set; }
    public string GroupName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}