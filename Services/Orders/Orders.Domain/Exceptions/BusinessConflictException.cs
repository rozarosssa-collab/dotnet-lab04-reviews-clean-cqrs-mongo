namespace Orders.Domain.Exceptions;

/// <summary>
/// Дія суперечить поточному стану даних: недопустимий перехід статусу, дубль ключа,
/// повторна оплата (HTTP 409).
/// </summary>
public sealed class BusinessConflictException : DomainException
{
    public BusinessConflictException(string message) : base(message) { }
}
