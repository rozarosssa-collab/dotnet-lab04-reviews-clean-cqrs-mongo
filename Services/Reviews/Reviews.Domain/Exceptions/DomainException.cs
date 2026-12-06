namespace Reviews.Domain.Exceptions;

/// <summary>Порушення бізнес-правила предметної області.</summary>
public class DomainException(string message) : Exception(message);
