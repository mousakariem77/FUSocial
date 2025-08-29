namespace APIService.DTO;

public class DocumentDTO
{
    public Guid DocumentId { get; set; }

    public long? UserId { get; set; }

    public long AdminId { get; set; }

    public string? FullName { get; set; } = null!;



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
    public bool? IsDeleted { get; set; }

    public long? UpdatedBy { get; set; }

    public long? CreatedBy { get; set; }

    public string? UpdatedByName { get; set; }

    public string? DeletedByName { get; set; } // <-- Thêm trường string


    public long? DeletedBy { get; set; }


    public string UserFullName { get; set; } = string.Empty;
    public string UserProfilePicture { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;

    public string SubjectName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;

    public long SemesterId { get; set; }
    public string MajorName { get; set; } = string.Empty;

    public long MajorId { get; set; }

    public List<DocumentRatingDTO> Ratings { get; set; } = new(); // ✅ Thêm vào DocumentDTO

    public double? AverageRating { get; set; }

    public override string ToString()
    {
        return $"DocumentDTO:\n" +
               $"- DocumentId: {DocumentId}\n" +
               $"- UserId: {UserId}\n" +
               $"- AdminId: {AdminId}\n" +
               $"- FullName: {FullName}\n" +
               $"- SubjectId: {SubjectId}\n" +
               $"- Title: {Title}\n" +
               $"- Description: {Description}\n" +
               $"- FileType: {FileType}\n" +
               $"- FilePath: {FilePath}\n" +
               $"- Visibility: {Visibility}\n" +
               $"- DownloadCount: {DownloadCount}\n" +
               $"- Status: {Status}\n" +
               $"- CreatedAt: {CreatedAt}\n" +
               $"- UpdatedAt: {UpdatedAt}\n" +
               $"- IsDeleted: {IsDeleted}\n";
    }
}