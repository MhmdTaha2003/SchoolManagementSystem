using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Entities;

namespace SchoolManagement.Domain.Assessment.Entities;

/// <summary>
/// A student's marks for one grade subject in one semester. Marks are nullable until entered.
/// Ranges: midterm 0–30, participation 0–20, final 0–50 (total max 100). No averages or pass/fail logic.
/// Domain verifies that enrollment, grade subject and semester agree on academic year and grade (via the supplied
/// objects at creation). Application must check: the editing teacher is assigned to the section/subject (Admin is
/// view-only), plus unique (StudentEnrollmentId, GradeSubjectId, SemesterId). Mark changes stamp
/// LastModified*; a full change history needs an audit log.
/// </summary>
public sealed class StudentSubjectResult : BaseEntity
{
    public const decimal MaxMidterm = 30m;
    public const decimal MaxParticipation = 20m;
    public const decimal MaxFinal = 50m;
    public const decimal MaxTotal = MaxMidterm + MaxParticipation + MaxFinal;

    public Guid StudentEnrollmentId { get; private set; }
    public Guid GradeSubjectId { get; private set; }
    public Guid SemesterId { get; private set; }
    public decimal? MidtermMark { get; private set; }
    public decimal? ParticipationMark { get; private set; }
    public decimal? FinalMark { get; private set; }
    public DateTimeOffset? LastModifiedAt { get; private set; }
    public Guid? LastModifiedByUserId { get; private set; }

    /// <summary>Sum of the marks entered so far (missing marks count as 0).</summary>
    public decimal Total => (MidtermMark ?? 0m) + (ParticipationMark ?? 0m) + (FinalMark ?? 0m);

    private StudentSubjectResult() { }

    /// <param name="enrollmentSection">The section the enrollment currently belongs to.</param>
    public static StudentSubjectResult Create(StudentEnrollment enrollment, Section enrollmentSection,
        GradeSubject gradeSubject, Semester semester)
    {
        Guard.That(enrollmentSection.Id == enrollment.SectionId, "The supplied section does not match the enrollment.");
        Guard.That(enrollment.AcademicYearId == gradeSubject.AcademicYearId
                   && semester.AcademicYearId == gradeSubject.AcademicYearId,
            "Enrollment, grade subject and semester must belong to the same academic year.");
        Guard.That(enrollmentSection.GradeId == gradeSubject.GradeId,
            "The grade subject does not belong to the student's grade.");

        return new StudentSubjectResult
        {
            StudentEnrollmentId = enrollment.Id,
            GradeSubjectId = gradeSubject.Id,
            SemesterId = semester.Id
        };
    }

    public void UpdateMidtermMark(decimal? mark, Guid modifiedByUserId, DateTimeOffset modifiedAt)
    {
        ValidateMark(mark, MaxMidterm, "Midterm");
        MidtermMark = mark;
        Stamp(modifiedByUserId, modifiedAt);
    }

    public void UpdateParticipationMark(decimal? mark, Guid modifiedByUserId, DateTimeOffset modifiedAt)
    {
        ValidateMark(mark, MaxParticipation, "Participation");
        ParticipationMark = mark;
        Stamp(modifiedByUserId, modifiedAt);
    }

    public void UpdateFinalMark(decimal? mark, Guid modifiedByUserId, DateTimeOffset modifiedAt)
    {
        ValidateMark(mark, MaxFinal, "Final");
        FinalMark = mark;
        Stamp(modifiedByUserId, modifiedAt);
    }

    private static void ValidateMark(decimal? mark, decimal max, string label)
    {
        if (mark is null) return;
        Guard.That(mark >= 0m && mark <= max, $"{label} mark must be between 0 and {max}.");
    }

    private void Stamp(Guid userId, DateTimeOffset at)
    {
        LastModifiedByUserId = Guard.NotEmpty(userId, nameof(userId));
        LastModifiedAt = at;
    }
}
