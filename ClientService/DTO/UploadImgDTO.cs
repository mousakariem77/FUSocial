namespace ClientService.DTO;

public class UploadImgDTO
{
    public long userId { get; set; }
    public IFormFile? File { get; set; }
}