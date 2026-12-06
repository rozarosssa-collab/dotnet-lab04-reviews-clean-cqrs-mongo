namespace Catalog.Domain.Exceptions;

/// <summary>Дія суперечить поточному стану даних (дубль SKU, категорія не порожня) — HTTP 409.</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
