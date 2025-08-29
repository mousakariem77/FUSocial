namespace Exceptions;

public class DuplicateUsernameException : Exception
{
    public DuplicateUsernameException()
        : base("The username already exists in the system.")
    {
    }

    public DuplicateUsernameException(string username)
        : base($"The username '{username}' already exists in the system.")
    {
    }

    public DuplicateUsernameException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}