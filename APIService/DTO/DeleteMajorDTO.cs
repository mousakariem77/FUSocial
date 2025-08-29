namespace APIService.DTO;

public class DeleteMajorDTO
{
    public long MajorId { get; set; }
    public long? DeletedBy { get; set; }
    public bool? IsDeleted { get; set; }
}