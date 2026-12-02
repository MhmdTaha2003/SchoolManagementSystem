using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Assignments.Entities;

/// <summary>One immutable submission attempt. Created only through <see cref="AssignmentSubmission.Submit"/>.</summary>
public sealed class SubmissionAttempt : BaseEntity
{
    private readonly List<SubmissionAttachment> _attachments = [];

    public Guid AssignmentSubmissionId { get; private set; }
    public int AttemptNumber { get; private set; }
    public string? TextResponse { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public IReadOnlyCollection<SubmissionAttachment> Attachments => _attachments.AsReadOnly();

    private SubmissionAttempt() { }

    internal SubmissionAttempt(Guid submissionId, int attemptNumber, string? textResponse,
        IReadOnlyCollection<Guid> fileAssetIds, DateTimeOffset submittedAt)
    {
        Guard.That(attemptNumber >= 1, "Attempt numbers start at 1.");
        Guard.That(fileAssetIds.Distinct().Count() == fileAssetIds.Count, "The same file cannot be attached twice.");

        AssignmentSubmissionId = submissionId;
        AttemptNumber = attemptNumber;
        TextResponse = Guard.Optional(textResponse, nameof(textResponse), 8000);
        SubmittedAt = submittedAt;
        Guard.That(TextResponse is not null || fileAssetIds.Count > 0, "A submission needs a text response or at least one file.");

        foreach (var fileId in fileAssetIds)
            _attachments.Add(new SubmissionAttachment(Id, fileId));
    }
}
