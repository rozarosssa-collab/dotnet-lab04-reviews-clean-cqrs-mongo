namespace Orders.Domain.Exceptions;

/// <summary>
/// Бізнес-валідація, що потребує стану з БД (товар існує, клієнт указаний) — HTTP 400.
/// Не плутати з System.ComponentModel.DataAnnotations.ValidationException.
/// </summary>
public sealed class ValidationException : DomainException
{
    public ValidationException(string message) : base(message) { }
}
