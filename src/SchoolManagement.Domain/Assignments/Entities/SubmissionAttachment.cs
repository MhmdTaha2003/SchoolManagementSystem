using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Assignments.Entities;

public sealed class SubmissionAttachment : BaseEntity
{
    public Guid SubmissionAttemptId { get; private set; }
    public Guid FileAssetId { get; private set; }

    private SubmissionAttachment() { }

    internal SubmissionAttachment(Guid attemptId, Guid fileAssetId)
    {
        SubmissionAttemptId = attemptId;
        FileAssetId = Guard.NotEmpty(fileAssetId, nameof(fileAssetId));
    }
}
