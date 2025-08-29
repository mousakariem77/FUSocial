namespace ClientService.DTO;

public class DocumentViewModel
{
    public Guid DocumentId { get; set; }

    public long UserId { get; set; }

    public long? SubjectId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string FileType { get; set; } = null!;

    public string FilePath { get; set; } = null!;

    public string? Visibility { get; set; }

    public int? DownloadCount { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public SubjectDTO Subject { get; set; }
    public UserDTO User { get; set; }

    // Change these to properties with getters and setters
    public string SubjectName { get; set; }
    public string UserName { get; set; }

    // Or add a method to calculate these values
    public void SetDisplayNames()
    {
        SubjectName = Subject?.SubjectName ?? "N/A";
        UserName = User?.FullName ?? "Unknown User";
    }
}