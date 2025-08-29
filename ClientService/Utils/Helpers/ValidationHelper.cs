using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ClientService.Utils.Helpers;

public class ValidationHelper
{
    public static bool ValidateModel<T>(T model, ModelStateDictionary modelState)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        var isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        if (!isValid)
            foreach (var validationResult in validationResults)
            foreach (var memberName in validationResult.MemberNames)
                modelState.AddModelError(memberName, validationResult.ErrorMessage);

        return isValid;
    }
}