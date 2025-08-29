namespace Models;

public class Favorite
{
    public long FavId { get; set; }

    public long UserId { get; set; }

    public string? Category { get; set; }

    public string? ItemName { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual User User { get; set; } = null!;
}