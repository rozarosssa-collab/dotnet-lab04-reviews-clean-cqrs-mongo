using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Явний виклик валідатора FluentValidation (автоматична інтеграція застаріла).
    /// Повертає null, якщо дані коректні, або готову відповідь 400 з ValidationProblemDetails.
    /// </summary>
    protected async Task<ActionResult?> ValidateAsync<T>(IValidator<T> validator, T model, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(model, ct);
        if (result.IsValid) return null;

        // через ModelState відповідь збирає стандартна фабрика: ті самі type і traceId,
        // що й у помилок DataAnnotations
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
        return ValidationProblem(ModelState);
    }
}
