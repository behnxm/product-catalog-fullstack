namespace ProductCatalog.Domain.Exceptions;

public abstract class DomainException(string message) : Exception(message);
