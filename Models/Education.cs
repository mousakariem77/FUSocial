namespace Models;

public class Education
{
    public long EduId { get; set; }

    public long UserId { get; set; }

    public string? Campus { get; set; }

    public string? SchoolName { get; set; }

    public string? Major { get; set; }

    public int? GraduationYear { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual User User { get; set; } = null!;
}