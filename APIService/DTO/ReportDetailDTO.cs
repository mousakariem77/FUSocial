namespace APIService.DTO;

public class ReportDetailDTO
{
    public ReportDTO Report { get; set; }
    public UserDTO TargetUser { get; set; }
    public PostDTO TargetPost { get; set; }
    public GroupDTO TargetGroup { get; set; }
    public GroupMemberDTO TargetGroupMember { get; set; }
    public CommentDTO TargetComment { get; set; }
    public DocumentDTO Document { get; set; }
}