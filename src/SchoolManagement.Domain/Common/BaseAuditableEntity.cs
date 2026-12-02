namespace SchoolManagement.Domain.Common;

/// <summary>
/// Entity that records when it was created. The timestamp is supplied by the caller
/// (Application layer clock) so Domain stays deterministic and testable.
/// Modification audit fields (LastModifiedAt/By) are declared explicitly on the entities that need them.
/// </summary>
public abstract class BaseAuditableEntity : BaseEntity
{
    public DateTimeOffset CreatedAt { get; protected set; }
}
