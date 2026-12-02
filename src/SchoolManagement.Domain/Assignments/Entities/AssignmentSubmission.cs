using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Entities;
using SchoolManagement.Domain.Students.Enums;

namespace SchoolManagement.Domain.Assignments.Entities;

/// <summary>
/// A student's submission for an assignment: the container for all attempts. All attempts are preserved and the
/// highest attempt number is the current submission. Attempt numbers are assigned here (1, 2, 3…), never by callers.
/// Application/database: unique (AssignmentId, StudentEnrollmentId), unique (AssignmentSubmissionId, AttemptNumber),
/// optimistic concurrency so two concurrent resubmits cannot both take the same number, and that attached files are
/// Available and uploaded by the student.
/// </summary>
public sealed class AssignmentSubmission : BaseAuditableEntity
{
    private readonly List<SubmissionAttempt> _attempts = [];

    public Guid AssignmentId { get; private set; }
    public Guid StudentEnrollmentId { get; private set; }
    public IReadOnlyCollection<SubmissionAttempt> Attempts => _attempts.AsReadOnly();

    /// <summary>The latest attempt, or null if none has been made yet.</summary>
    public SubmissionAttempt? CurrentAttempt => _attempts.MaxBy(a => a.AttemptNumber);

    private AssignmentSubmission() { }

    public static AssignmentSubmission Create(Assignment assignment, StudentEnrollment enrollment, DateTimeOffset createdAt)
    {
        Guard.That(enrollment.Status == EnrollmentStatus.Active, "Only students with an active enrollment can submit.");
        Guard.That(enrollment.AcademicYearId == assignment.AcademicYearId && enrollment.SectionId == assignment.SectionId,
            "The student is not enrolled in the section and academic year targeted by this assignment.");

        return new AssignmentSubmission
        {
            AssignmentId = assignment.Id,
            StudentEnrollmentId = enrollment.Id,
            CreatedAt = createdAt
        };
    }

    public SubmissionAttempt Submit(Assignment assignment, string? textResponse, IEnumerable<Guid>? fileAssetIds,
        DateTimeOffset now)
    {
        Guard.That(assignment.Id == AssignmentId, "This submission belongs to a different assignment.");
        Guard.That(assignment.Status == Enums.AssignmentStatus.Published, "The assignment is not open for submissions.");
        Guard.That(now <= assignment.DueDate, "The due date has passed; submissions are no longer accepted.");

        var nextNumber = (_attempts.Count == 0 ? 0 : _attempts.Max(a => a.AttemptNumber)) + 1;
        var attempt = new SubmissionAttempt(Id, nextNumber, textResponse, (fileAssetIds ?? []).ToList(), now);
        _attempts.Add(attempt);
        return attempt;
    }
}
