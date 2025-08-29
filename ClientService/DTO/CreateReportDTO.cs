namespace ClientService.DTO;

public class CreateReportDTO
{
    public string TargetType { get; set; } // "Post", "Comment", "User", "Group" 

    public Guid DocumentId { get; set; }
    public long TargetId { get; set; }
    public string Reason { get; set; }
    public long? GroupId { get; set; } // Optional group context
}