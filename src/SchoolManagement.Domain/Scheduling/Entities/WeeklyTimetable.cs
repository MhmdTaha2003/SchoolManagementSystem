using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Scheduling.Enums;
using SchoolManagement.Domain.Teachers.Entities;

namespace SchoolManagement.Domain.Scheduling.Entities;

/// <summary>
/// Aggregate root for a year's weekly timetable: periods and entries. Only editable while Draft.
/// Domain enforces: valid, non-overlapping periods with unique names; entries reference an existing period; the
/// assignment is an active subject-teacher assignment of the same academic year; no teacher or section is booked
/// twice in the same period/day of this timetable.
/// Conflict detection needs the TeacherAssignment of every existing entry, so <see cref="AddEntry"/> takes a lookup
/// that the Application layer must populate (it throws if one is missing). Not enforced here: conflicts across
/// different timetables, and the unique (WeeklyTimetableId, SchoolPeriodId, DayOfWeek, TeacherAssignmentId) index.
/// </summary>
public sealed class WeeklyTimetable : BaseAuditableEntity
{
    private readonly List<SchoolPeriod> _periods = [];
    private readonly List<TimetableEntry> _entries = [];

    public Guid AcademicYearId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public TimetableStatus Status { get; private set; }
    public IReadOnlyCollection<SchoolPeriod> Periods => _periods.OrderBy(p => p.DisplayOrder).ToList().AsReadOnly();
    public IReadOnlyCollection<TimetableEntry> Entries => _entries.AsReadOnly();

    private WeeklyTimetable() { }

    public static WeeklyTimetable Create(Guid academicYearId, string name, DateTimeOffset createdAt) => new()
    {
        AcademicYearId = Guard.NotEmpty(academicYearId, nameof(academicYearId)),
        Name = Guard.NotBlank(name, nameof(name), 100),
        Status = TimetableStatus.Draft,
        CreatedAt = createdAt
    };

    public void Rename(string name)
    {
        EnsureDraft();
        Name = Guard.NotBlank(name, nameof(name), 100);
    }

    public SchoolPeriod AddPeriod(string name, TimeOnly startTime, TimeOnly endTime)
    {
        EnsureDraft();
        var period = new SchoolPeriod(Id, name, startTime, endTime,
            (_periods.Count == 0 ? 0 : _periods.Max(p => p.DisplayOrder)) + 1);

        Guard.That(_periods.All(p => !string.Equals(p.Name, period.Name, StringComparison.OrdinalIgnoreCase)),
            "A period with this name already exists in the timetable.");
        Guard.That(_periods.All(p => !p.OverlapsWith(startTime, endTime)), "Periods must not overlap.");

        _periods.Add(period);
        return period;
    }

    public void RemovePeriod(Guid periodId)
    {
        EnsureDraft();
        var period = _periods.FirstOrDefault(p => p.Id == periodId)
                     ?? throw new DomainException("The period was not found in this timetable.");
        Guard.That(_entries.All(e => e.SchoolPeriodId != periodId), "A period that has timetable entries cannot be removed.");
        _periods.Remove(period);
    }

    /// <param name="knownAssignments">Assignments of all existing entries (by id), used for conflict detection.</param>
    public TimetableEntry AddEntry(Guid periodId, DayOfWeek day, TeacherAssignment assignment,
        IReadOnlyDictionary<Guid, TeacherAssignment> knownAssignments)
    {
        EnsureDraft();
        Guard.That(_periods.Any(p => p.Id == periodId), "The period does not belong to this timetable.");
        Guard.That(!assignment.IsHomeroom, "Only subject teacher assignments can be scheduled in the timetable.");
        Guard.That(assignment.IsActive, "The teacher assignment is not active.");
        Guard.That(assignment.AcademicYearId == AcademicYearId, "The teacher assignment belongs to a different academic year.");

        foreach (var existing in _entries.Where(e => e.SchoolPeriodId == periodId && e.DayOfWeek == day))
        {
            var other = knownAssignments.TryGetValue(existing.TeacherAssignmentId, out var a)
                ? a
                : throw new DomainException("Assignment details are required for every existing timetable entry.");
            Guard.That(other.TeacherId != assignment.TeacherId, "The teacher is already scheduled in this period.");
            Guard.That(other.SectionId != assignment.SectionId, "The section already has a lesson in this period.");
        }

        var entry = new TimetableEntry(Id, periodId, day, assignment.Id);
        _entries.Add(entry);
        return entry;
    }

    public void RemoveEntry(Guid entryId)
    {
        EnsureDraft();
        var entry = _entries.FirstOrDefault(e => e.Id == entryId)
                    ?? throw new DomainException("The entry was not found in this timetable.");
        _entries.Remove(entry);
    }

    public void Publish()
    {
        Guard.That(Status == TimetableStatus.Draft, "Only a draft timetable can be published.");
        Status = TimetableStatus.Published;
    }

    public void Archive()
    {
        Guard.That(Status == TimetableStatus.Published, "Only a published timetable can be archived.");
        Status = TimetableStatus.Archived;
    }

    private void EnsureDraft() => Guard.That(Status == TimetableStatus.Draft, "Only a draft timetable can be edited.");
}
