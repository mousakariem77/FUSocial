using System;
using System.Collections.Generic;

namespace Models;

public partial class Message
{
    public long MessageId { get; set; }

    public long SenderId { get; set; }

    public long? ReceiverId { get; set; }

    public long? ReplyToMessageId { get; set; }

    public string? Content { get; set; }

    public string? Status { get; set; }

    public bool? Like { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? DeletedBy { get; set; }

    public bool? DeletedBySender { get; set; }

    public bool? DeletedByReceiver { get; set; }

    public long? GroupId { get; set; }

    public bool? IsGroupMessage { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual User? Receiver { get; set; }

    public virtual User Sender { get; set; } = null!;
}
