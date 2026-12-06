namespace Catalog.Domain.Exceptions;

/// <summary>Порушено інваріант сутності (наприклад, від'ємний залишок) — HTTP 409.</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
