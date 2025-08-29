using System.ComponentModel.DataAnnotations;

namespace ClientService.Validation;

public class DateGreaterThanAttribute : ValidationAttribute
{
    private readonly string _comparisonProperty;

    public DateGreaterThanAttribute(string comparisonProperty)
    {
        _comparisonProperty = comparisonProperty;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var currentValue = value as DateTime?;
        var property = validationContext.ObjectType.GetProperty(_comparisonProperty);

        if (property == null)
            return new ValidationResult($"The property '{_comparisonProperty}' does not exist.");

        var comparisonValue = property.GetValue(validationContext.ObjectInstance) as DateTime?;

        if (currentValue != null && comparisonValue != null && currentValue <= comparisonValue)
            return new ValidationResult(ErrorMessage ?? "The end date must be later than the start date.");

        return ValidationResult.Success;
    }
}