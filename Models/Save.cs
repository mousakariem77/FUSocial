namespace Models;

public class Save
{
    public long SaveId { get; set; }

    public long UserId { get; set; }

    public long PostId { get; set; }

    public Guid? DocumentId { get; set; }

    public string Type { get; set; } = null!;

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Document? Document { get; set; }

    public virtual Post Post { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}