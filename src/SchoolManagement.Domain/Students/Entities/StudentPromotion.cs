using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Enums;

namespace SchoolManagement.Domain.Students.Entities;

/// <summary>
/// Records a year-end decision linking a student's two enrollments; neither enrollment is modified, so
/// history is preserved. Promoted requires the target grade to be exactly one above; Repeated requires the same grade.
/// The Application layer must resolve the grades from each enrollment's section and ensure the target year is later
/// and that at most one promotion exists per from-enrollment (unique FromEnrollmentId).
/// </summary>
public sealed class StudentPromotion : BaseEntity
{
    public Guid StudentId { get; private set; }
    public Guid FromEnrollmentId { get; private set; }
    public Guid ToEnrollmentId { get; private set; }
    public PromotionDecision Decision { get; private set; }
    public DateOnly DecisionDate { get; private set; }
    public string? Notes { get; private set; }
    public Guid DecidedByUserId { get; private set; }

    private StudentPromotion() { }

    public static StudentPromotion Decide(StudentEnrollment from, Grade fromGrade, StudentEnrollment to, Grade toGrade,
        PromotionDecision decision, DateOnly decisionDate, string? notes, Guid decidedByUserId)
    {
        Guard.DefinedEnum(decision, nameof(decision));
        Guard.That(from.StudentId == to.StudentId, "Both enrollments must belong to the same student.");
        Guard.That(from.AcademicYearId != to.AcademicYearId, "The enrollments must be in different academic years.");

        var expected = decision == PromotionDecision.Promoted ? fromGrade.Number + 1 : fromGrade.Number;
        Guard.That(toGrade.Number == expected,
            decision == PromotionDecision.Promoted
                ? "A promoted student must move to the next grade."
                : "A repeating student must stay in the same grade.");

        return new StudentPromotion
        {
            StudentId = from.StudentId,
            FromEnrollmentId = from.Id,
            ToEnrollmentId = to.Id,
            Decision = decision,
            DecisionDate = Guard.NotDefault(decisionDate, nameof(decisionDate)),
            Notes = Guard.Optional(notes, nameof(notes), 1000),
            DecidedByUserId = Guard.NotEmpty(decidedByUserId, nameof(decidedByUserId))
        };
    }
}
