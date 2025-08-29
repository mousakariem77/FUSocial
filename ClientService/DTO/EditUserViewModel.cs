namespace ClientService.DTO;

public class EditUserViewModel
{
    public UserDTO User { get; set; }

    public List<CampusDTO> Campus { get; set; }
}