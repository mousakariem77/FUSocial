namespace APIService.DTO;

public class ResponseDTO<T>
{
    public string Message { get; set; } = "";
    public T? Result { get; set; }
    public bool IsSuccess { get; set; } = true;
    public PaginationDTO? Pagination { get; set; }
}