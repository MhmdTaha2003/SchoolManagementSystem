using SchoolManagement.Domain.Academic.Enums;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Academic.Entities;

/// <summary>
/// Aggregate root for an academic year and its two semesters.
/// Domain enforces: start &lt; end, semesters inside the year, no overlap, First before Second, at most two
/// semesters, activation only when both exist, and immutability once closed.
/// NOT enforceable here (needs other records): "only one Active year at a time" (Application check plus a
/// filtered unique index) and "exactly two semesters persisted" (Application check plus database constraint).
/// </summary>
public sealed class AcademicYear : BaseAuditableEntity
{
    public const int RequiredSemesterCount = 2;

    private readonly List<Semester> _semesters = [];

    public string Name { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public AcademicYearStatus Status { get; private set; }
    public IReadOnlyCollection<Semester> Semesters => _semesters.AsReadOnly();
    public bool HasRequiredSemesters => _semesters.Count == RequiredSemesterCount;

    private AcademicYear() { }


    public static AcademicYear Create(string name, DateOnly startDate, DateOnly endDate, DateTimeOffset createdAt)
    {
        var year = new AcademicYear
        {
            Name = Guard.NotBlank(name, nameof(name), 50),
            Status = AcademicYearStatus.Planned,
            CreatedAt = createdAt
        };
        year.SetDates(startDate, endDate);
        return year;
    }

    public Semester? GetSemester(SemesterName name) => _semesters.FirstOrDefault(s => s.Name == name);

    public void Rename(string name)
    {
        EnsureNotClosed();
        Name = Guard.NotBlank(name, nameof(name), 50);
    }

    public void Reschedule(DateOnly startDate, DateOnly endDate)
    {
        EnsureNotClosed();
        Guard.NotDefault(startDate, nameof(startDate));
        Guard.NotDefault(endDate, nameof(endDate));
        Guard.That(startDate < endDate, "Academic year start date must be before its end date.");
        foreach (var s in _semesters)
            Guard.That(s.StartDate >= startDate && s.EndDate <= endDate,
                "The academic year must still contain all of its semesters.");
        StartDate = startDate;
        EndDate = endDate;
    }

    public Semester AddSemester(SemesterName name, DateOnly startDate, DateOnly endDate)
    {
        EnsureNotClosed();
        Guard.DefinedEnum(name, nameof(name));
        Guard.That(_semesters.Count < RequiredSemesterCount, "An academic year has exactly two semesters.");
        Guard.That(GetSemester(name) is null, $"The {name} semester already exists in this academic year.");

        var semester = new Semester(Id, name, startDate, endDate);
        ValidatePlacement(semester, ignore: null);
        _semesters.Add(semester);
        return semester;
    }

    public void RescheduleSemester(SemesterName name, DateOnly startDate, DateOnly endDate)
    {
        EnsureNotClosed();
        var semester = GetRequired(name);
        Guard.That(semester.Status != SemesterStatus.Closed, "A closed semester cannot be changed.");
        var candidate = new Semester(Id, name, startDate, endDate);
        ValidatePlacement(candidate, ignore: semester);
        semester.SetDates(startDate, endDate);
    }

    public void Activate()
    {
        Guard.That(Status == AcademicYearStatus.Planned, "Only a planned academic year can be activated.");
        Guard.That(HasRequiredSemesters, "Both semesters must be defined before the academic year is activated.");
        Status = AcademicYearStatus.Active;
    }

    public void ActivateSemester(SemesterName name)
    {
        Guard.That(Status == AcademicYearStatus.Active, "Semesters can only be activated in an active academic year.");
        var semester = GetRequired(name);
        Guard.That(_semesters.All(s => s.Status != SemesterStatus.Active), "Another semester is already active.");
        semester.Activate();
    }

    public void CloseSemester(SemesterName name)
    {
        Guard.That(Status == AcademicYearStatus.Active, "Semesters can only be closed in an active academic year.");
        GetRequired(name).Close();
    }

    /// <summary>Closes the year and every semester; all historical data is retained untouched.</summary>
    public void Close()
    {
        Guard.That(Status == AcademicYearStatus.Active, "Only an active academic year can be closed.");
        foreach (var s in _semesters) s.ForceClose();
        Status = AcademicYearStatus.Closed;
    }

    private void ValidatePlacement(Semester candidate, Semester? ignore)
    {
        Guard.That(candidate.StartDate >= StartDate && candidate.EndDate <= EndDate,
            "Semester dates must be within the academic year.");

        foreach (var other in _semesters.Where(s => s != ignore))
        {
            Guard.That(candidate.StartDate > other.EndDate || other.StartDate > candidate.EndDate,
                "Semester periods must not overlap.");
            var (first, second) = candidate.Name == SemesterName.First ? (candidate, other) : (other, candidate);
            Guard.That(first.EndDate < second.StartDate, "The First semester must end before the Second semester starts.");
        }
    }

    private void SetDates(DateOnly startDate, DateOnly endDate)
    {
        Guard.NotDefault(startDate, nameof(startDate));
        Guard.NotDefault(endDate, nameof(endDate));
        Guard.That(startDate < endDate, "Academic year start date must be before its end date.");
        StartDate = startDate;
        EndDate = endDate;
    }

    private Semester GetRequired(SemesterName name)
        => GetSemester(name) ?? throw new DomainException($"The {name} semester has not been defined.");

    private void EnsureNotClosed()
        => Guard.That(Status != AcademicYearStatus.Closed, "A closed academic year is read-only.");
}
