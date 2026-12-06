using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Reviews.Application.Behaviors;

/// <summary>
/// Крайня обгортка pipeline: бачить і запит, і результат, і відмову ще до обробника.
/// Відмову валідації логує окремим рядком, щоб було видно, що обробник не виконувався.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var name = typeof(TRequest).Name;
        logger.LogInformation("Handling {RequestName} {@Request}", name, request);

        try
        {
            var response = await next(ct);
            logger.LogInformation("Handled {RequestName} -> {ResponseType}", name, typeof(TResponse).Name);
            return response;
        }
        catch (ValidationException ex)
        {
            logger.LogWarning(
                "{RequestName} rejected by validation, handler was not executed: {Errors}",
                name, ex.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}"));
            throw;
        }
        catch (Exception ex)
        {
            // стек і рівень Error додає глобальний обробник помилок у WebApi
            logger.LogWarning("{RequestName} failed with {ExceptionType}: {Message}",
                name, ex.GetType().Name, ex.Message);
            throw;
        }
    }
}
