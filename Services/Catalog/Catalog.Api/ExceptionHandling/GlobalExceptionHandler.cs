using Catalog.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.ExceptionHandling;

/// <summary>
/// Єдина точка, де винятки стають HTTP-відповідями (ProblemDetails, RFC 9457) і єдине місце,
/// де їх логують — один раз на виняток. Подробиці 500 бачить лише Development; у production
/// клієнт отримує безпечний загальний текст і traceId.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetails, IHostEnvironment environment,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _environment = environment;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
            return true;         // клієнт сам перервав запит

        var status = exception switch
        {
            EntityNotFoundException => StatusCodes.Status404NotFound,
            ValidationException     => StatusCodes.Status400BadRequest,
            ConflictException       => StatusCodes.Status409Conflict,
            DomainException         => StatusCodes.Status409Conflict,
            _                       => StatusCodes.Status500InternalServerError
        };

        if (status == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Request {Path} failed", http.Request.Path);
        else
            _logger.LogWarning("Request {Path} rejected: {ExceptionType}: {Message}",
                http.Request.Path, exception.GetType().Name, exception.Message);

        ProblemDetails problem = exception switch
        {
            ValidationException v => new ValidationProblemDetails(
                v.Errors.ToDictionary(e => e.Key, e => e.Value)) { Title = "Validation failed" },
            EntityNotFoundException => new ProblemDetails { Title = "Resource not found" },
            ConflictException or DomainException => new ProblemDetails { Title = "Conflict" },
            _ => new ProblemDetails { Title = "Internal server error" }
        };

        problem.Status = status;
        problem.Detail = status == StatusCodes.Status500InternalServerError
            ? (_environment.IsDevelopment() ? exception.ToString() : "An unexpected error occurred.")
            : exception.Message;

        http.Response.StatusCode = status;
        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = problem
        });
    }
}
