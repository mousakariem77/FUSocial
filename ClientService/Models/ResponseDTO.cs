using ClientService.DTO;

namespace ClientService.Models;

public class ResponseDTO<T>
{
    public T? Result { get; set; }
    public string Message { get; set; } = "";
    public bool IsSuccess { get; set; } = true;
    public PaginationDTO? Pagination { get; set; }
}