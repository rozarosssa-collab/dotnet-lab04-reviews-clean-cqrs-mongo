namespace Catalog.Domain.Exceptions;

/// <summary>Потрібного запису не існує — HTTP 404.</summary>
public class EntityNotFoundException : Exception
{
    public EntityNotFoundException(string entity, object key)
        : base($"{entity} with id '{key}' was not found") { }

    public EntityNotFoundException(string message) : base(message) { }
}
