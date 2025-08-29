namespace APIService.DTO;

public class FileDTO
{
    public long userId { get; set; }

    public IFormFile file { get; set; }
}