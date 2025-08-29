namespace Exceptions;

public class DuplicateStudentIdException : Exception
{
    public DuplicateStudentIdException()
        : base("The student ID already exists in the system.")
    {
    }

    public DuplicateStudentIdException(string studentId)
        : base($"The student ID '{studentId}' already exists in the system.")
    {
    }

    public DuplicateStudentIdException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}