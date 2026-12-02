using SchoolManagement.Domain.Academic.Enums;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Academic.Entities;

/// <summary>
/// One of the two semesters of an <see cref="AcademicYear"/>. Created and mutated only through the
/// academic year aggregate, which enforces date containment, ordering and non-overlap.
/// </summary>
public sealed class Semester : BaseEntity
{
    public Guid AcademicYearId { get; private set; }
    public SemesterName Name { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public SemesterStatus Status { get; private set; }

    private Semester() { }

    internal Semester(Guid academicYearId, SemesterName name, DateOnly startDate, DateOnly endDate)
    {
        AcademicYearId = Guard.NotEmpty(academicYearId, nameof(academicYearId));
        Name = Guard.DefinedEnum(name, nameof(name));
        SetDates(startDate, endDate);
        Status = SemesterStatus.Planned;
    }

    public bool Contains(DateOnly date) => date >= StartDate && date <= EndDate;

    internal void SetDates(DateOnly startDate, DateOnly endDate)
    {
        Guard.NotDefault(startDate, nameof(startDate));
        Guard.NotDefault(endDate, nameof(endDate));
        Guard.That(startDate < endDate, "Semester start date must be before its end date.");
        StartDate = startDate;
        EndDate = endDate;
    }

    internal void Activate()
    {
        Guard.That(Status == SemesterStatus.Planned, "Only a planned semester can be activated.");
        Status = SemesterStatus.Active;
    }

    internal void Close()
    {
        Guard.That(Status == SemesterStatus.Active, "Only an active semester can be closed.");
        Status = SemesterStatus.Closed;
    }

    internal void ForceClose() => Status = SemesterStatus.Closed;
}
