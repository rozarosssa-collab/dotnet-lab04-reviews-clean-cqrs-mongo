namespace Orders.Domain.Exceptions;

/// <summary>Спільний предок усіх очікуваних помилок домену; усе інше — це справжні збої (500).</summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}
