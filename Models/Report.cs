using System;
using System.Collections.Generic;

namespace Models;

public partial class Report
{
    public long ReportId { get; set; }

    public long ReporterId { get; set; }

    public string TargetType { get; set; } = null!;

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

    public Guid? DocumentId { get; set; }

    public virtual Document? Document { get; set; }

    public virtual Group? Group { get; set; }

    public virtual User? Handler { get; set; }

    public virtual User Reporter { get; set; } = null!;
}
