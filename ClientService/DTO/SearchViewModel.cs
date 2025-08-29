namespace ClientService.DTO;

public class SearchViewModel
{
    public string Keyword { get; set; }
    public List<PostDTO> Posts { get; set; }

    public List<PostViewModel> Post { get; set; } = new();
    public List<UserDTO> Users { get; set; }
    public UserDTO User { get; set; } = new();
}