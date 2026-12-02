using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Scheduling.Entities;

/// <summary>
/// An exam slot for a section and grade subject within a semester (separate from the weekly timetable).
/// Domain verifies semester/grade-subject year agreement, section/grade-subject grade agreement, date inside the
/// semester and EndTime &gt; StartTime. Exam clashes for a section are an Application check.
/// </summary>
public sealed class ExamScheduleEntry : BaseEntity
{
    public Guid SemesterId { get; private set; }
    public Guid GradeSubjectId { get; private set; }
    public Guid SectionId { get; private set; }
    public DateOnly ExamDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? Notes { get; private set; }

    private ExamScheduleEntry() { }

    public static ExamScheduleEntry Create(Semester semester, GradeSubject gradeSubject, Section section,
        DateOnly examDate, TimeOnly startTime, TimeOnly endTime, string? notes = null)
    {
        Guard.That(semester.AcademicYearId == gradeSubject.AcademicYearId,
            "The semester and the grade subject belong to different academic years.");
        Guard.That(section.GradeId == gradeSubject.GradeId, "The grade subject does not belong to the section's grade.");

        var entry = new ExamScheduleEntry
        {
            SemesterId = semester.Id,
            GradeSubjectId = gradeSubject.Id,
            SectionId = section.Id
        };
        entry.Reschedule(semester, examDate, startTime, endTime);
        entry.Notes = Guard.Optional(notes, nameof(notes), 500);
        return entry;
    }

    public void Reschedule(Semester semester, DateOnly examDate, TimeOnly startTime, TimeOnly endTime)
    {
        Guard.That(semester.Id == SemesterId, "The exam belongs to a different semester.");
        Guard.NotDefault(examDate, nameof(examDate));
        Guard.That(semester.Contains(examDate), "The exam date must fall within the semester.");
        Guard.That(endTime > startTime, "The exam end time must be after its start time.");
        ExamDate = examDate;
        StartTime = startTime;
        EndTime = endTime;
    }

    public void UpdateNotes(string? notes) => Notes = Guard.Optional(notes, nameof(notes), 500);
}
