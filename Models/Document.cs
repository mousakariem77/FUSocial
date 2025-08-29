using System;
using System.Collections.Generic;

namespace Models;

public partial class Document
{
    public Guid DocumentId { get; set; }

    public long? UserId { get; set; }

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

    public long? CreatedBy { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Admin? CreatedByNavigation { get; set; }

    public virtual ICollection<DocumentRating> DocumentRatings { get; set; } = new List<DocumentRating>();

    public virtual ICollection<Post> Posts { get; set; } = new List<Post>();

    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();

    public virtual Subject? Subject { get; set; }

    public virtual Admin? UpdatedByNavigation { get; set; }

    public virtual User? User { get; set; }
}
