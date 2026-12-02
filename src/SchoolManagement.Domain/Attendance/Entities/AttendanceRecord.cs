using SchoolManagement.Domain.Attendance.Enums;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Attendance.Entities;

/// <summary>One student's attendance in a session. Changed only through <see cref="AttendanceSession"/>.</summary>
public sealed class AttendanceRecord : BaseEntity
{
    public Guid AttendanceSessionId { get; private set; }
    public Guid StudentEnrollmentId { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset? LastModifiedAt { get; private set; }
    public Guid? LastModifiedByUserId { get; private set; }

    private AttendanceRecord() { }

    internal AttendanceRecord(Guid sessionId, Guid enrollmentId, AttendanceStatus status, string? notes)
    {
        AttendanceSessionId = sessionId;
        StudentEnrollmentId = enrollmentId;
        Status = Guard.DefinedEnum(status, nameof(status));
        Notes = Guard.Optional(notes, nameof(notes), 500);
    }

    internal void Correct(AttendanceStatus status, string? notes, Guid modifiedByUserId, DateTimeOffset modifiedAt)
    {
        Status = Guard.DefinedEnum(status, nameof(status));
        Notes = Guard.Optional(notes, nameof(notes), 500);
        LastModifiedByUserId = Guard.NotEmpty(modifiedByUserId, nameof(modifiedByUserId));
        LastModifiedAt = modifiedAt;
    }
}
