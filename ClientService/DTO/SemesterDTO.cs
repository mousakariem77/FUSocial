namespace ClientService.DTO;

public class SemesterDTO
{
    public long SemesterId { get; set; }
    public string? SemesterName { get; set; } = null!;
    public string? Description { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }
    public long? DeletedBy { get; set; }
    public bool? IsDeleted { get; set; }
    public string? CreatedByName { get; set; }
    public string? UpdatedByName { get; set; }
    public string? DeletedByName { get; set; }
}