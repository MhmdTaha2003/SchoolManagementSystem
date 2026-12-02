using SchoolManagement.Domain.Attendance.Enums;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Entities;
using SchoolManagement.Domain.Students.Enums;
using SchoolManagement.Domain.Teachers.Entities;

namespace SchoolManagement.Domain.Attendance.Entities;

/// <summary>
/// Attendance for one section on one date. Domain enforces: records only for active enrollments of this
/// section/year, one record per enrollment, the optional recording teacher assignment must be an active homeroom
/// assignment for this section/year, and corrections stamp LastModifiedAt/By.
/// Requires Application/database: "who may create/correct" (Admin or the section's homeroom teacher only), unique
/// (SectionId, AttendanceDate), unique (AttendanceSessionId, StudentEnrollmentId), and a persistent audit trail of
/// corrections (LastModified* only keeps the latest change).
/// RecordedByTeacherAssignmentId is null when an Admin records attendance.
/// </summary>
public sealed class AttendanceSession : BaseAuditableEntity
{
    private readonly List<AttendanceRecord> _records = [];

    public Guid AcademicYearId { get; private set; }
    public Guid SectionId { get; private set; }
    public DateOnly AttendanceDate { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public Guid? RecordedByTeacherAssignmentId { get; private set; }
    public IReadOnlyCollection<AttendanceRecord> Records => _records.AsReadOnly();

    private AttendanceSession() { }

    public static AttendanceSession Create(Guid academicYearId, Guid sectionId, DateOnly attendanceDate,
        Guid createdByUserId, DateTimeOffset createdAt, TeacherAssignment? recordedBy = null)
    {
        Guard.NotEmpty(academicYearId, nameof(academicYearId));
        Guard.NotEmpty(sectionId, nameof(sectionId));

        if (recordedBy is not null)
        {
            Guard.That(recordedBy.IsHomeroom, "Only a homeroom teacher assignment can record attendance.");
            Guard.That(recordedBy.IsActive, "The teacher assignment is not active.");
            Guard.That(recordedBy.SectionId == sectionId && recordedBy.AcademicYearId == academicYearId,
                "The teacher assignment does not belong to this section and academic year.");
        }

        return new AttendanceSession
        {
            AcademicYearId = academicYearId,
            SectionId = sectionId,
            AttendanceDate = Guard.NotDefault(attendanceDate, nameof(attendanceDate)),
            CreatedByUserId = Guard.NotEmpty(createdByUserId, nameof(createdByUserId)),
            RecordedByTeacherAssignmentId = recordedBy?.Id,
            CreatedAt = createdAt
        };
    }

    public AttendanceRecord AddRecord(StudentEnrollment enrollment, AttendanceStatus status, string? notes = null)
    {
        Guard.That(enrollment.AcademicYearId == AcademicYearId, "The enrollment belongs to a different academic year.");
        Guard.That(enrollment.SectionId == SectionId, "The enrollment belongs to a different section.");
        Guard.That(enrollment.Status == EnrollmentStatus.Active, "Attendance can only be recorded for active enrollments.");
        Guard.That(_records.All(r => r.StudentEnrollmentId != enrollment.Id),
            "An attendance record already exists for this student in this session.");

        var record = new AttendanceRecord(Id, enrollment.Id, status, notes);
        _records.Add(record);
        return record;
    }

    public void CorrectRecord(Guid studentEnrollmentId, AttendanceStatus status, string? notes,
        Guid modifiedByUserId, DateTimeOffset modifiedAt)
    {
        var record = _records.FirstOrDefault(r => r.StudentEnrollmentId == studentEnrollmentId)
                     ?? throw new DomainException("No attendance record exists for this student in this session.");
        record.Correct(status, notes, modifiedByUserId, modifiedAt);
    }
}
