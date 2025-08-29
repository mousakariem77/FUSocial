using System.ComponentModel.DataAnnotations;

namespace ClientService.Validation;

public class MaxFileSizeAttribute : ValidationAttribute
{
    private readonly int _maxFileSize;

    public MaxFileSizeAttribute(int maxFileSize)
    {
        _maxFileSize = maxFileSize;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFile file)
            return ValidationResult.Success; // Null or non-file values are valid

        if (file.Length > _maxFileSize)
        {
            var maxSizeMB = _maxFileSize / (1024.0 * 1024.0);
            return new ValidationResult(ErrorMessage ?? $"Kích thước file không được vượt quá {maxSizeMB:F1}MB");
        }

        return ValidationResult.Success;
    }
}