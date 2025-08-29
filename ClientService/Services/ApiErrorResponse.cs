namespace ClientService.Services;

public class ApiErrorResponse
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public object Data { get; set; }
}

//public class ApiResponse<T>
//{
//    public bool Success { get; set; }
//    public string Message { get; set; }
//    public T Data { get; set; }
//}