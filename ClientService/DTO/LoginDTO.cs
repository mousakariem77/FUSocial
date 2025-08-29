using System.ComponentModel.DataAnnotations;

namespace ClientService.DTO;

public class LoginDTO
{
    [Required(ErrorMessage = "Username is required")]
    [MinLength(3, ErrorMessage = "Username must be at least 3 characters")]
    [MaxLength(50, ErrorMessage = "Username must be at most 50 characters")]
    [Display(Name = "Username")]
    public string username { get; set; }

    [Required(ErrorMessage = "Password is required")]
    [MinLength(3, ErrorMessage = "Password must be at least 3 characters")]
    [MaxLength(100, ErrorMessage = "Password must be at most 100 characters")]
    [Display(Name = "Password")]
    public string password { get; set; }

    public bool RememberMe { get; set; } = false;
}