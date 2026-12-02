using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Assignments.Enums;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Teachers.Entities;
using SchoolManagement.Domain.Teachers.Enums;

namespace SchoolManagement.Domain.Assignments.Entities;

/// <summary>
/// Homework targeted at one grade subject and one section, owned by a subject-teacher assignment.
/// Domain verifies section/grade subject/teacher-assignment consistency at creation. Application must check that the
/// caller is the assigned teacher. No grading or feedback in v1.
/// </summary>
public sealed class Assignment : BaseAuditableEntity
{
    public Guid AcademicYearId { get; private set; }
    public Guid GradeSubjectId { get; private set; }
    public Guid SectionId { get; private set; }
    public Guid TeacherAssignmentId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset DueDate { get; private set; }
    public AssignmentStatus Status { get; private set; }

    private Assignment() { }

    public static Assignment Create(Section section, GradeSubject gradeSubject, TeacherAssignment teacherAssignment,
        string title, string description, DateTimeOffset dueDate, DateTimeOffset createdAt)
    {
        Guard.That(section.GradeId == gradeSubject.GradeId, "The grade subject does not belong to the section's grade.");
        Guard.That(teacherAssignment.AssignmentType == TeacherAssignmentType.SubjectTeacher,
            "Assignments must be owned by a subject teacher assignment.");
        Guard.That(teacherAssignment.IsActive, "The teacher assignment is not active.");
        Guard.That(teacherAssignment.SectionId == section.Id && teacherAssignment.GradeSubjectId == gradeSubject.Id
                   && teacherAssignment.AcademicYearId == gradeSubject.AcademicYearId,
            "The teacher assignment does not match the section, subject and academic year.");
        Guard.That(dueDate > createdAt, "The due date must be in the future.");

        return new Assignment
        {
            AcademicYearId = gradeSubject.AcademicYearId,
            GradeSubjectId = gradeSubject.Id,
            SectionId = section.Id,
            TeacherAssignmentId = teacherAssignment.Id,
            Title = Guard.NotBlank(title, nameof(title), 200),
            Description = Guard.Text(description, nameof(description), 4000),
            DueDate = dueDate,
            Status = AssignmentStatus.Draft,
            CreatedAt = createdAt
        };
    }

    public void UpdateDetails(string title, string description)
    {
        EnsureNotClosed();
        Title = Guard.NotBlank(title, nameof(title), 200);
        Description = Guard.Text(description, nameof(description), 4000);
    }

    public void ChangeDueDate(DateTimeOffset dueDate, DateTimeOffset now)
    {
        EnsureNotClosed();
        Guard.That(dueDate > now, "The due date must be in the future.");
        DueDate = dueDate;
    }

    public void Publish()
    {
        Guard.That(Status == AssignmentStatus.Draft, "Only a draft assignment can be published.");
        Status = AssignmentStatus.Published;
    }

    public void Close()
    {
        Guard.That(Status == AssignmentStatus.Published, "Only a published assignment can be closed.");
        Status = AssignmentStatus.Closed;
    }

    /// <summary>True when students may submit (or resubmit) at <paramref name="now"/>.</summary>
    public bool AcceptsSubmissions(DateTimeOffset now) => Status == AssignmentStatus.Published && now <= DueDate;

    private void EnsureNotClosed() => Guard.That(Status != AssignmentStatus.Closed, "A closed assignment cannot be changed.");
}
