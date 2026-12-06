namespace Orders.Domain.Exceptions;

/// <summary>Потрібного запису не існує (HTTP 404).</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }
}
