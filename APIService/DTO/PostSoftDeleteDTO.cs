namespace APIService.DTO;

public class PostSoftDeleteDTO
{
    public long PostId { get; set; }
    public long? UpdatedBy { get; set; }
    public long? DeletedBy { get; set; }
    public bool? IsDeleted { get; set; }
}