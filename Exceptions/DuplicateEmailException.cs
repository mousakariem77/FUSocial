namespace Exceptions;

public class DuplicateEmailException : Exception
{
    public DuplicateEmailException()
        : base("The email already exists in the system.")
    {
    }

    public DuplicateEmailException(string email)
        : base($"The email '{email}' already exists in the system.")
    {
    }

    public DuplicateEmailException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}