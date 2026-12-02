using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Academic.Enums;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Tests;

public class AcademicTests
{
    private static readonly DateOnly Sep1 = new(2026, 9, 1);

    [Fact]
    public void AcademicYear_requires_start_before_end()
    {
        Assert.Throws<DomainException>(() => AcademicYear.Create("Y", Sep1, Sep1, TestData.Now));
        Assert.Throws<DomainException>(() => AcademicYear.Create("Y", Sep1, Sep1.AddDays(-1), TestData.Now));
        Assert.Throws<DomainException>(() => AcademicYear.Create(" ", Sep1, Sep1.AddYears(1), TestData.Now));
    }

    [Fact]
    public void New_academic_year_is_planned()
        => Assert.Equal(AcademicYearStatus.Planned, TestData.Year().Status);

    [Fact]
    public void Semester_must_be_inside_the_academic_year()
    {
        var year = TestData.Year(withSemesters: false);
        Assert.Throws<DomainException>(() => year.AddSemester(SemesterName.First, Sep1.AddDays(-1), new DateOnly(2027, 1, 1)));
        Assert.Throws<DomainException>(() => year.AddSemester(SemesterName.First, Sep1, new DateOnly(2027, 7, 1)));
    }

    [Fact]
    public void Semester_requires_start_before_end()
    {
        var year = TestData.Year(withSemesters: false);
        Assert.Throws<DomainException>(() => year.AddSemester(SemesterName.First, Sep1.AddDays(10), Sep1.AddDays(10)));
    }

    [Fact]
    public void Semesters_must_not_overlap()
    {
        var year = TestData.Year(withSemesters: false);
        year.AddSemester(SemesterName.First, Sep1, new DateOnly(2027, 1, 15));
        Assert.Throws<DomainException>(() => year.AddSemester(SemesterName.Second, new DateOnly(2027, 1, 15), new DateOnly(2027, 6, 30)));
    }

    [Fact]
    public void First_semester_cannot_come_after_second()
    {
        var year = TestData.Year(withSemesters: false);
        year.AddSemester(SemesterName.Second, Sep1, new DateOnly(2027, 1, 15));
        Assert.Throws<DomainException>(() => year.AddSemester(SemesterName.First, new DateOnly(2027, 1, 16), new DateOnly(2027, 6, 30)));
    }

    [Fact]
    public void Year_has_at_most_two_semesters_and_no_duplicate_names()
    {
        var year = TestData.Year();
        Assert.Equal(2, year.Semesters.Count);
        Assert.Throws<DomainException>(() => year.AddSemester(SemesterName.First, Sep1, Sep1.AddDays(5)));

        var other = TestData.Year(withSemesters: false);
        other.AddSemester(SemesterName.First, Sep1, new DateOnly(2027, 1, 15));
        Assert.Throws<DomainException>(() => other.AddSemester(SemesterName.First, new DateOnly(2027, 2, 1), new DateOnly(2027, 3, 1)));
    }

    [Fact]
    public void Year_cannot_be_activated_without_both_semesters()
    {
        var year = TestData.Year(withSemesters: false);
        year.AddSemester(SemesterName.First, Sep1, new DateOnly(2027, 1, 15));
        Assert.Throws<DomainException>(year.Activate);
    }

    [Fact]
    public void Only_one_semester_can_be_active_at_a_time()
    {
        var year = TestData.Year(activate: true);
        year.ActivateSemester(SemesterName.First);
        Assert.Throws<DomainException>(() => year.ActivateSemester(SemesterName.Second));
        year.CloseSemester(SemesterName.First);
        year.ActivateSemester(SemesterName.Second);
        Assert.Equal(SemesterStatus.Active, year.GetSemester(SemesterName.Second)!.Status);
    }

    [Fact]
    public void Closing_year_closes_semesters_and_makes_it_read_only()
    {
        var year = TestData.Year(activate: true);
        year.Close();

        Assert.Equal(AcademicYearStatus.Closed, year.Status);
        Assert.All(year.Semesters, s => Assert.Equal(SemesterStatus.Closed, s.Status));
        Assert.Throws<DomainException>(() => year.Rename("x"));
        Assert.Throws<DomainException>(() => year.Reschedule(Sep1, Sep1.AddYears(1)));
        Assert.Equal(2, year.Semesters.Count); // history preserved
    }

    [Fact]
    public void Year_cannot_shrink_to_exclude_a_semester()
    {
        var year = TestData.Year();
        Assert.Throws<DomainException>(() => year.Reschedule(Sep1, new DateOnly(2027, 3, 1)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void Grade_accepts_numbers_1_to_10(int number) => Assert.Equal(number, TestData.Grade(number).Number);

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(-1)]
    public void Grade_rejects_numbers_outside_1_to_10(int number)
        => Assert.Throws<DomainException>(() => TestData.Grade(number));

    [Fact]
    public void Subject_code_is_normalised_to_upper_case()
        => Assert.Equal("MATH", Subject.Create(" math ", "رياضيات", "Mathematics").Code);

    [Fact]
    public void Section_requires_a_grade_and_a_name()
    {
        Assert.Throws<DomainException>(() => Section.Create(Guid.Empty, "A"));
        Assert.Throws<DomainException>(() => Section.Create(Guid.NewGuid(), ""));
    }
}
