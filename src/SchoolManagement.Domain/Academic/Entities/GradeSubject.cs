using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Academic.Entities;

/// <summary>
/// Year-specific curriculum entry: a subject taught to a grade in an academic year.
/// Unique (AcademicYearId, GradeId, SubjectId) is a database constraint.
/// </summary>
public sealed class GradeSubject : BaseEntity
{
    public Guid AcademicYearId { get; private set; }
    public Guid GradeId { get; private set; }
    public Guid SubjectId { get; private set; }
    public bool IsActive { get; private set; }

    private GradeSubject() { }

    public static GradeSubject Create(Guid academicYearId, Guid gradeId, Guid subjectId) => new()
    {
        AcademicYearId = Guard.NotEmpty(academicYearId, nameof(academicYearId)),
        GradeId = Guard.NotEmpty(gradeId, nameof(gradeId)),
        SubjectId = Guard.NotEmpty(subjectId, nameof(subjectId)),
        IsActive = true
    };

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
