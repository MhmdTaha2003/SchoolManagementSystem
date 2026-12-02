using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Students.Entities;

/// <summary>Immutable history record of a within-grade section change. Created only by <see cref="StudentEnrollment"/>.</summary>
public sealed class StudentTransfer : BaseAuditableEntity
{
    public Guid StudentEnrollmentId { get; private set; }
    public Guid FromSectionId { get; private set; }
    public Guid ToSectionId { get; private set; }
    public DateOnly TransferDate { get; private set; }
    public string? Reason { get; private set; }

    private StudentTransfer() { }

    internal StudentTransfer(Guid enrollmentId, Guid fromSectionId, Guid toSectionId, DateOnly transferDate,
        string? reason, DateTimeOffset createdAt)
    {
        StudentEnrollmentId = enrollmentId;
        FromSectionId = fromSectionId;
        ToSectionId = toSectionId;
        TransferDate = Guard.NotDefault(transferDate, nameof(transferDate));
        Reason = Guard.Optional(reason, nameof(reason), 500);
        CreatedAt = createdAt;
    }
}
