using System;
using System.Collections.Generic;

namespace Models;

public partial class Semester
{
    public long SemesterId { get; set; }

    public string SemesterName { get; set; } = null!;

    public string? Description { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual Admin? CreatedByNavigation { get; set; }

    public virtual ICollection<Subject> Subjects { get; set; } = new List<Subject>();
}
