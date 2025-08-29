namespace ClientService.DTO;

public class ReportDTO
{
    public long ReportId { get; set; }

    public long? ReporterId { get; set; }

    public string TargetType { get; set; } = null!;

    public Guid DocumentId { get; set; }

    public long TargetId { get; set; }

    public long? GroupId { get; set; }

    public string? Reason { get; set; }

    public string? Status { get; set; }

    public long? HandlerId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual GroupDTO? Group { get; set; }

    public virtual AdminDTO? Handler { get; set; }
    public virtual UserDTO? TargetUser { get; set; }
    public virtual UserDTO? Reporter { get; set; } = null!;
    public virtual PostDTO? TargetPost { get; set; }
}