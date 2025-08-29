using System;
using System.Collections.Generic;

namespace Models;

public partial class Subject
{
    public long SubjectId { get; set; }

    public string SubjectName { get; set; } = null!;

    public long MajorId { get; set; }

    public long SemesterId { get; set; }

    public string? Description { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Admin? CreatedByNavigation { get; set; }

    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();

    public virtual Major Major { get; set; } = null!;

    public virtual Semester Semester { get; set; } = null!;
}
