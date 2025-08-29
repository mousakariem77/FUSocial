namespace Exceptions;

public class ObjectAlreadyExistsException : Exception
{
    public ObjectAlreadyExistsException()
        : base("The object already exists.")
    {
    }

    public ObjectAlreadyExistsException(string objectName)
        : base($"{objectName} already exists.")
    {
    }

    public ObjectAlreadyExistsException(string objectName, string id)
        : base($"{objectName} with ID '{id}' already exists.")
    {
    }

    public ObjectAlreadyExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}