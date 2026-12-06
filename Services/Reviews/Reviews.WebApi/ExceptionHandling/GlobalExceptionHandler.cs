using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Reviews.Domain.Exceptions;

namespace Reviews.WebApi.ExceptionHandling;

/// <summary>
/// Єдина точка, де винятки, зокрема MongoDB-специфічні, стають відповідями ProblemDetails (RFC 9457).
/// Подробиці 500 бачить лише Development; у production клієнт отримує загальний текст і traceId.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
            return true;                                    // клієнт сам перервав запит

        var status = exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            ValidationException => StatusCodes.Status400BadRequest,
            DomainException => StatusCodes.Status400BadRequest,
            ConflictException => StatusCodes.Status409Conflict,         // зокрема конфлікт версій
            MongoWriteException { WriteError.Category: ServerErrorCategory.DuplicateKey }
                => StatusCodes.Status409Conflict,                       // порушення унікального індексу
            MongoWriteException => StatusCodes.Status400BadRequest,     // інші помилки запису
            MongoConnectionException => StatusCodes.Status503ServiceUnavailable,
            // сервер недоступний: драйвер не може вибрати сервер за serverSelectionTimeoutMS
            TimeoutException when IsServerSelectionTimeout(exception) => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        // очікувані відмови клієнта — попередження без стеку; збої сервера — помилка зі стеком
        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Request {Path} failed with {Status}", http.Request.Path, status);
        else
            logger.LogWarning("Request {Path} rejected with {Status}: {ExceptionType}: {Message}",
                http.Request.Path, status, exception.GetType().Name, exception.Message);

        ProblemDetails problem = exception switch
        {
            ValidationException v => new ValidationProblemDetails(
                v.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
            {
                Title = "Validation failed"
            },
            NotFoundException => new ProblemDetails { Title = "Resource not found" },
            DomainException => new ProblemDetails { Title = "Business rule violated" },
            ConflictException => new ProblemDetails { Title = "Conflict" },
            MongoWriteException when status == StatusCodes.Status409Conflict
                => new ProblemDetails { Title = "Duplicate value" },
            MongoWriteException => new ProblemDetails { Title = "Write rejected" },
            _ when status == StatusCodes.Status503ServiceUnavailable
                => new ProblemDetails { Title = "Database is unavailable" },
            _ => new ProblemDetails { Title = "Internal server error" }
        };

        problem.Status = status;
        problem.Detail = status switch
        {
            StatusCodes.Status500InternalServerError => environment.IsDevelopment()
                ? exception.ToString()
                : "An unexpected error occurred.",
            StatusCodes.Status400BadRequest when exception is ValidationException
                => "One or more validation errors occurred.",
            StatusCodes.Status503ServiceUnavailable => "The database is temporarily unavailable. Try again later.",
            StatusCodes.Status409Conflict when exception is MongoWriteException
                => "A document with the same unique key already exists.",
            StatusCodes.Status400BadRequest when exception is MongoWriteException
                => "The database rejected the write.",
            _ => exception.Message
        };

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private static bool IsServerSelectionTimeout(Exception ex) =>
        ex.Message.Contains("selecting a server", StringComparison.OrdinalIgnoreCase);
}
