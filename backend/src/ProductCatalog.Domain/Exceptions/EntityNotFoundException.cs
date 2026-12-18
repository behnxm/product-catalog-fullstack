namespace ProductCatalog.Domain.Exceptions;

public sealed class EntityNotFoundException(string entityName, object key)
    : DomainException($"{entityName} with identifier '{key}' was not found.");
