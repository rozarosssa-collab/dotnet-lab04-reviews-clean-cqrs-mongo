namespace Catalog.Domain.Exceptions;

/// <summary>
/// Бізнес-валідація, якій потрібен стан із БД (категорія існує, мітка існує) — HTTP 400.
/// Не плутати з FluentValidation.ValidationException: тут помилки привʼязані до полів запиту.
/// </summary>
public class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(string field, string message)
        : base(message)
    {
        Errors = new Dictionary<string, string[]> { [field] = new[] { message } };
    }
}
