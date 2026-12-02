using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Scheduling.Entities;

/// <summary>
/// One lesson slot (period + day) taught under a teacher assignment. The section is deliberately not stored: it is
/// derived from the assignment to avoid inconsistent data.
/// </summary>
public sealed class TimetableEntry : BaseEntity
{
    public Guid WeeklyTimetableId { get; private set; }
    public Guid SchoolPeriodId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public Guid TeacherAssignmentId { get; private set; }

    private TimetableEntry() { }

    internal TimetableEntry(Guid timetableId, Guid periodId, DayOfWeek day, Guid teacherAssignmentId)
    {
        WeeklyTimetableId = timetableId;
        SchoolPeriodId = periodId;
        DayOfWeek = Guard.DefinedEnum(day, nameof(day));
        TeacherAssignmentId = teacherAssignmentId;
    }
}
