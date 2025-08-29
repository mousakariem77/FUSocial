namespace ClientService.DTO;

public class CommentViewDetailModel
{
    public PostViewModel Post { get; set; }

    public long cmtId { get; set; }
    public CommentBasicInfo Comment { get; set; }
}