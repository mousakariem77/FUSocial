using System.ComponentModel.DataAnnotations;
using ClientService.Validation;

namespace ClientService.DTO;

public class DocumentDTO
{
    public Guid DocumentId { get; set; }

    public long? UserId { get; set; }

    [Required(ErrorMessage = "Subject is required")]
    public long? SubjectId { get; set; }

    [Required(ErrorMessage = "Title is required")]
    [StringLength(100, ErrorMessage = "Title cannot be only whitespace")]
    public string Title { get; set; } = null!;

    [Required(ErrorMessage = "Description is required")]
    [MaxLength(1000, ErrorMessage = "Description cannot be only whitespace")]
    public string? Description { get; set; }

    public string FileType { get; set; } = null!;

    [Required(ErrorMessage = "File path is required")]
    [MaxFileSize(7 * 1024 * 1024, ErrorMessage = "File must not exceed 7MB")]
    public string FilePath { get; set; } = null!;

    public string? Visibility { get; set; }

    public int? DownloadCount { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? CreatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }
    public string? UserFullName { get; set; }
    public string? UserProfilePicture { get; set; }
    public string? UserEmail { get; set; }

    public string? DeletedByName { get; set; }


    public long AdminId { get; set; }

    public string? FullName { get; set; } = null!;

    public string? UpdatedByName { get; set; }

    public string SubjectName { get; set; }
    public string SemesterName { get; set; }

    [Required(ErrorMessage = "Semester is required")]
    public long SemesterId { get; set; }
    public string MajorName { get; set; }

    [Required(ErrorMessage = "Major is required")]
    public long MajorId { get; set; }

    //public double? AverageRating { get; set; }
    //public int? UserRating { get; set; }

    //public List<DocumentRatingDTO> Ratings { get; set; } = new();

    public bool CanEdit { get; set; } = false;
    public bool CanDelete { get; set; } = false;

    public double? AverageRating { get; set; }
    public int? UserRating { get; set; }
    public List<DocumentRatingDTO> Ratings { get; set; } = new();


}