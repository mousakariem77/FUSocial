using System.ComponentModel.DataAnnotations;

namespace ClientService.Validation;

public class AllowedExtensionsAttribute : ValidationAttribute
{
    private readonly string[] _extensions;

    public AllowedExtensionsAttribute(string[] extensions)
    {
        _extensions = extensions;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFile file)
            return ValidationResult.Success; // Null or non-file values are valid

        var extension = Path.GetExtension(file.FileName);

        if (string.IsNullOrEmpty(extension)) return new ValidationResult(ErrorMessage ?? "File phải có phần mở rộng");

        if (!_extensions.Contains(extension.ToLower()))
            return new ValidationResult(ErrorMessage ??
                                        $"Chỉ chấp nhận các file có phần mở rộng: {string.Join(", ", _extensions)}");

        return ValidationResult.Success;
    }
}