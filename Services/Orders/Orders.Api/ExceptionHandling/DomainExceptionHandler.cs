using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Orders.Domain.Exceptions;

namespace Orders.Api.ExceptionHandling;

/// <summary>
/// Єдине місце, де винятки стають HTTP-відповідями (ProblemDetails, RFC 9457). Контролери
/// не містять try/catch. Помилки домену віддають своє повідомлення; будь-що інше — це збій
/// сервера: клієнт отримує загальний текст без технічних подробиць (зокрема без повідомлень
/// SQL Server), а деталі лишаються в журналі.
/// </summary>
public sealed class DomainExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<DomainExceptionHandler> _logger;

    public DomainExceptionHandler(IProblemDetailsService problemDetails,
        ILogger<DomainExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        // клієнт сам перервав запит — це не помилка сервера
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
            return true;

        var (status, title, detail) = exception switch
        {
            NotFoundException e         => (StatusCodes.Status404NotFound, "Resource not found", e.Message),
            BusinessConflictException e => (StatusCodes.Status409Conflict, "Business rule conflict", e.Message),
            ValidationException e       => (StatusCodes.Status400BadRequest, "Validation failed", e.Message),
            _                           => (StatusCodes.Status500InternalServerError, "Internal server error",
                                            "An unexpected error occurred. Use the traceId when reporting it.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                http.Request.Method, http.Request.Path);
        else
            _logger.LogInformation("{ExceptionType} -> HTTP {Status}: {Message}",
                exception.GetType().Name, status, exception.Message);

        http.Response.StatusCode = status;
        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail }
        });
    }
}
