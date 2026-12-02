using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Teachers.Enums;

namespace SchoolManagement.Domain.Teachers.Entities;

/// <summary>
/// Assigns a teacher to a section for an academic year, either as homeroom teacher (no subject) or as subject
/// teacher (with a year-specific <see cref="GradeSubject"/> of the section's grade).
/// Domain enforces the type/subject rule and year/grade consistency. These need database/Application checks:
/// at most one ACTIVE homeroom per (section, year) → filtered unique index; no duplicate
/// (teacher, year, section, grade subject) → unique index.
/// </summary>
public sealed class TeacherAssignment : BaseEntity
{
    public Guid TeacherId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SectionId { get; private set; }
    public Guid? GradeSubjectId { get; private set; }
    public TeacherAssignmentType AssignmentType { get; private set; }
    public bool IsActive { get; private set; }

    private TeacherAssignment() { }

    public static TeacherAssignment CreateHomeroom(Guid teacherId, Guid academicYearId, Section section) => new()
    {
        TeacherId = Guard.NotEmpty(teacherId, nameof(teacherId)),
        AcademicYearId = Guard.NotEmpty(academicYearId, nameof(academicYearId)),
        SectionId = section.Id,
        GradeSubjectId = null,
        AssignmentType = TeacherAssignmentType.HomeroomTeacher,
        IsActive = true
    };

    public static TeacherAssignment CreateSubjectTeacher(Guid teacherId, Section section, GradeSubject gradeSubject)
    {
        Guard.That(gradeSubject.GradeId == section.GradeId, "The subject must belong to the section's grade.");
        Guard.That(gradeSubject.IsActive, "Cannot assign a teacher to an inactive grade subject.");

        return new TeacherAssignment
        {
            TeacherId = Guard.NotEmpty(teacherId, nameof(teacherId)),
            AcademicYearId = gradeSubject.AcademicYearId,
            SectionId = section.Id,
            GradeSubjectId = gradeSubject.Id,
            AssignmentType = TeacherAssignmentType.SubjectTeacher,
            IsActive = true
        };
    }

    public bool IsHomeroom => AssignmentType == TeacherAssignmentType.HomeroomTeacher;

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
