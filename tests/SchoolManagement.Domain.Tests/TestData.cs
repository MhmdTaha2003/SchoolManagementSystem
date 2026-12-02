using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Academic.Enums;
using SchoolManagement.Domain.Students.Entities;
using SchoolManagement.Domain.Students.Enums;

namespace SchoolManagement.Domain.Tests;

/// <summary>Builders for valid domain objects used across tests.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);
    public static readonly Guid UserId = Guid.NewGuid();

    public static AcademicYear Year(bool withSemesters = true, bool activate = false)
    {
        var year = AcademicYear.Create("2026/2027", new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30), Now);
        if (withSemesters)
        {
            year.AddSemester(SemesterName.First, new DateOnly(2026, 9, 1), new DateOnly(2027, 1, 15));
            year.AddSemester(SemesterName.Second, new DateOnly(2027, 1, 16), new DateOnly(2027, 6, 30));
        }
        if (activate) year.Activate();
        return year;
    }

    public static Grade Grade(int number = 5) => Academic.Entities.Grade.Create(number, $"الصف {number}", $"Grade {number}");
    public static Section Section(Guid? gradeId = null, string name = "A") => Academic.Entities.Section.Create(gradeId ?? Guid.NewGuid(), name);
    public static GradeSubject GradeSubject(Guid yearId, Guid gradeId) => Academic.Entities.GradeSubject.Create(yearId, gradeId, Guid.NewGuid());

    public static Student Student(bool withUser = false)
    {
        var s = Students.Entities.Student.Create("S-001", "Sara", "Ali", new DateOnly(2015, 3, 2), Gender.Female);
        if (withUser) s.LinkUser(Guid.NewGuid());
        return s;
    }

    public static StudentEnrollment Enrollment(AcademicYear year, Section section, Student? student = null)
        => StudentEnrollment.Enroll(student ?? Student(), year, section, new DateOnly(2026, 9, 1));
}
