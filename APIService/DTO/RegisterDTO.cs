using System.Text.Json.Serialization;

namespace APIService.DTO;

public class RegisterDTO
{
    public string FullName { get; set; } = null!;

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string StudentId { get; set; }

    [JsonIgnore] public IFormFile File { get; set; }

    public bool IsAlumni { get; set; }
    public long? CampusId { get; set; }
}