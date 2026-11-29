namespace SchoolManagement.Domain.Common;

/// <summary>
/// Base type for all domain entities. Identity is carried by <see cref="Id"/>.
/// The key type (Guid) is a proposal pending approval; see docs/Project-Status/status.md.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
