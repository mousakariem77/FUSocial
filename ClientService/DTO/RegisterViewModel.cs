namespace ClientService.DTO;

public class RegisterViewModel
{
    public RegisterDTO RegisterDTO { get; set; }
    public List<CampusDTO> CampusList { get; set; } = new();
    public bool IsGoogleAuth { get; set; }
}