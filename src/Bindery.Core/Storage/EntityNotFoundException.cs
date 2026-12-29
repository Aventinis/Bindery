namespace Bindery.Core.Storage;

/// <summary>
/// Thrown when an operation refers to an entity that does not exist.
/// </summary>
public sealed class EntityNotFoundException : Exception
{
    public EntityNotFoundException()
    {
    }

    public EntityNotFoundException(string message)
        : base(message)
    {
    }

    public EntityNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public EntityNotFoundException(string entityName, Guid id)
        : base($"{entityName} '{id}' does not exist.")
    {
        EntityName = entityName;
        Id = id;
    }

    /// <summary>Name of the missing entity type, e.g. <c>Book</c>.</summary>
    public string? EntityName { get; }

    /// <summary>Id of the missing entity.</summary>
    public Guid? Id { get; }
}
