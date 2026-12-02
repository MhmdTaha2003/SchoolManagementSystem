using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Scheduling.Entities;

/// <summary>A named time slot in a weekly timetable. Managed through <see cref="WeeklyTimetable"/>.</summary>
public sealed class SchoolPeriod : BaseEntity
{
    public Guid WeeklyTimetableId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int DisplayOrder { get; private set; }

    private SchoolPeriod() { }

    internal SchoolPeriod(Guid timetableId, string name, TimeOnly startTime, TimeOnly endTime, int displayOrder)
    {
        Guard.That(startTime < endTime, "A period's start time must be before its end time.");
        WeeklyTimetableId = timetableId;
        Name = Guard.NotBlank(name, nameof(name), 50);
        StartTime = startTime;
        EndTime = endTime;
        DisplayOrder = displayOrder;
    }

    internal bool OverlapsWith(TimeOnly start, TimeOnly end) => StartTime < end && start < EndTime;
}
