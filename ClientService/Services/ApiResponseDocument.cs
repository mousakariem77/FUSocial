namespace ClientService.Services;

public class ApiResponseDocument<T>
{
    public bool Success { get; set; }
    public T Data { get; set; }
    public string Message { get; set; }
}