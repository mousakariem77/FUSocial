namespace ClientService.Utils.ExceptionCustom;

public class AccountLockedException : Exception
{
    public AccountLockedException()
        : base("Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên.")
    {
    }

    public AccountLockedException(string message)
        : base(message)
    {
    }

    public AccountLockedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public string? LockedEmail { get; set; }

    public DateTime? LockTime { get; set; }

    public string? LockReason { get; set; }

    public static AccountLockedException CreateWithDetails(string email, string? reason = null,
        DateTime? lockTime = null)
    {
        var exception = new AccountLockedException($"Tài khoản {email} đã bị khóa.")
        {
            LockedEmail = email,
            LockReason = reason ?? "Không rõ lý do",
            LockTime = lockTime ?? DateTime.Now
        };

        return exception;
    }
}