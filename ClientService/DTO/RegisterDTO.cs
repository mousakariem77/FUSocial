using System.ComponentModel.DataAnnotations;

namespace ClientService.DTO;

public class RegisterDTO
{
    [Required(ErrorMessage = "FullName is required.")]
    public string FullName { get; set; }

    [Required(ErrorMessage = "Username is required.")]
    [MinLength(3, ErrorMessage = "Username must be at least 3 characters long.")]
    public string Username { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters long.")]
    public string Password { get; set; }

    [Required(ErrorMessage = "Confirm password is required.")]
    [Compare("Password", ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; }

    [Required(ErrorMessage = "StudentID is required.")]
    [MinLength(8, ErrorMessage = "StudentID must be at least 8 characters long.")]
    public string StudentId { get; set; }

    public IFormFile? File { get; set; }

    public bool IsAlumni { get; set; }

    [Required(ErrorMessage = "Campus is required.")]
    public long? CampusId { get; set; }
}