using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Academic.Enums;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Enums;

namespace SchoolManagement.Domain.Students.Entities;

/// <summary>
/// A student's placement in a section for one academic year. This is the source of truth for the student's
/// grade/section; historical enrollments are kept (never deleted).
/// Section changes go through <see cref="TransferToSection"/>, which updates <see cref="SectionId"/> and appends the
/// <see cref="StudentTransfer"/> history entry in the same aggregate so both are saved atomically.
/// "One enrollment per student per academic year" is a unique (StudentId, AcademicYearId) database constraint.
/// </summary>
public sealed class StudentEnrollment : BaseEntity
{
    private readonly List<StudentTransfer> _transfers = [];

    public Guid StudentId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SectionId { get; private set; }
    public DateOnly EnrollmentDate { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public IReadOnlyCollection<StudentTransfer> Transfers => _transfers.AsReadOnly();

    private StudentEnrollment() { }

    public static StudentEnrollment Enroll(Student student, AcademicYear academicYear, Section section, DateOnly enrollmentDate)
    {
        Guard.That(student.IsActive, "An inactive student cannot be enrolled.");
        Guard.That(academicYear.Status != AcademicYearStatus.Closed, "Students cannot be enrolled in a closed academic year.");
        Guard.That(section.IsActive, "Students cannot be enrolled in an inactive section.");

        return new StudentEnrollment
        {
            StudentId = student.Id,
            AcademicYearId = academicYear.Id,
            SectionId = section.Id,
            EnrollmentDate = Guard.NotDefault(enrollmentDate, nameof(enrollmentDate)),
            Status = EnrollmentStatus.Active
        };
    }

    public StudentTransfer TransferToSection(Section currentSection, Section targetSection, DateOnly transferDate,
        string? reason, DateTimeOffset now)
    {
        Guard.That(Status == EnrollmentStatus.Active, "Only an active enrollment can be transferred.");
        Guard.That(currentSection.Id == SectionId, "The supplied current section does not match the enrollment.");
        Guard.That(targetSection.Id != SectionId, "The student is already in the target section.");
        Guard.That(targetSection.IsActive, "Cannot transfer to an inactive section.");
        Guard.That(targetSection.GradeId == currentSection.GradeId, "A transfer must stay within the same grade.");

        var transfer = new StudentTransfer(Id, SectionId, targetSection.Id, transferDate, reason, now);
        _transfers.Add(transfer);
        SectionId = targetSection.Id;
        return transfer;
    }

    public void Withdraw()
    {
        Guard.That(Status == EnrollmentStatus.Active, "Only an active enrollment can be withdrawn.");
        Status = EnrollmentStatus.Withdrawn;
    }

    public void Complete()
    {
        Guard.That(Status == EnrollmentStatus.Active, "Only an active enrollment can be completed.");
        Status = EnrollmentStatus.Completed;
    }
}
