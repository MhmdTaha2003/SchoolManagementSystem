using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Files.Entities;
using SchoolManagement.Domain.Files.Enums;
using SchoolManagement.Domain.Learning.Entities;
using SchoolManagement.Domain.Scheduling.Entities;
using SchoolManagement.Domain.Scheduling.Enums;
using SchoolManagement.Domain.Teachers.Entities;

namespace SchoolManagement.Domain.Tests;

public class SchedulingAndContentTests
{
    // ---- timetable ----

    private static WeeklyTimetable Timetable(Guid? yearId = null)
        => WeeklyTimetable.Create(yearId ?? Guid.NewGuid(), "Term 1", TestData.Now);

    private static TeacherAssignment Teaching(Guid yearId, Guid teacherId, Guid? sectionGradeId = null, Section? section = null)
    {
        var grade = sectionGradeId ?? Guid.NewGuid();
        section ??= TestData.Section(grade);
        return TeacherAssignment.CreateSubjectTeacher(teacherId, section, TestData.GradeSubject(yearId, section.GradeId));
    }

    [Fact]
    public void Period_requires_start_before_end_and_must_not_overlap()
    {
        var t = Timetable();
        t.AddPeriod("P1", new TimeOnly(8, 0), new TimeOnly(8, 45));

        Assert.Throws<DomainException>(() => t.AddPeriod("Bad", new TimeOnly(9, 0), new TimeOnly(9, 0)));
        Assert.Throws<DomainException>(() => t.AddPeriod("Bad", new TimeOnly(10, 0), new TimeOnly(9, 0)));
        Assert.Throws<DomainException>(() => t.AddPeriod("Overlap", new TimeOnly(8, 30), new TimeOnly(9, 15)));
        Assert.Throws<DomainException>(() => t.AddPeriod("p1", new TimeOnly(9, 0), new TimeOnly(9, 45)));

        var p2 = t.AddPeriod("P2", new TimeOnly(8, 45), new TimeOnly(9, 30)); // touching is fine
        Assert.Equal(2, p2.DisplayOrder);
    }

    [Fact]
    public void Entry_requires_same_year_subject_assignment_and_existing_period()
    {
        var year = Guid.NewGuid();
        var t = Timetable(year);
        var period = t.AddPeriod("P1", new TimeOnly(8, 0), new TimeOnly(8, 45));
        var known = new Dictionary<Guid, TeacherAssignment>();

        var wrongYear = Teaching(Guid.NewGuid(), Guid.NewGuid());
        var homeroom = TeacherAssignment.CreateHomeroom(Guid.NewGuid(), year, TestData.Section());
        var good = Teaching(year, Guid.NewGuid());

        Assert.Throws<DomainException>(() => t.AddEntry(period.Id, DayOfWeek.Monday, wrongYear, known));
        Assert.Throws<DomainException>(() => t.AddEntry(period.Id, DayOfWeek.Monday, homeroom, known));
        Assert.Throws<DomainException>(() => t.AddEntry(Guid.NewGuid(), DayOfWeek.Monday, good, known));
        Assert.NotNull(t.AddEntry(period.Id, DayOfWeek.Monday, good, known));
    }

    [Fact]
    public void Teacher_and_section_conflicts_in_the_same_slot_are_rejected()
    {
        var year = Guid.NewGuid();
        var t = Timetable(year);
        var p1 = t.AddPeriod("P1", new TimeOnly(8, 0), new TimeOnly(8, 45));
        var p2 = t.AddPeriod("P2", new TimeOnly(9, 0), new TimeOnly(9, 45));

        var teacher = Guid.NewGuid();
        var grade = Guid.NewGuid();
        var sectionA = TestData.Section(grade, "A");
        var first = Teaching(year, teacher, section: sectionA);
        var sameTeacherOtherSection = Teaching(year, teacher, grade, TestData.Section(grade, "B"));
        var otherTeacherSameSection = Teaching(year, Guid.NewGuid(), section: sectionA);
        var known = new Dictionary<Guid, TeacherAssignment>
        {
            [first.Id] = first,
            [sameTeacherOtherSection.Id] = sameTeacherOtherSection,
            [otherTeacherSameSection.Id] = otherTeacherSameSection
        };

        t.AddEntry(p1.Id, DayOfWeek.Sunday, first, known);

        Assert.Throws<DomainException>(() => t.AddEntry(p1.Id, DayOfWeek.Sunday, sameTeacherOtherSection, known));
        Assert.Throws<DomainException>(() => t.AddEntry(p1.Id, DayOfWeek.Sunday, otherTeacherSameSection, known));
        // different day or different period is fine
        t.AddEntry(p1.Id, DayOfWeek.Monday, sameTeacherOtherSection, known);
        t.AddEntry(p2.Id, DayOfWeek.Sunday, otherTeacherSameSection, known);
        Assert.Equal(3, t.Entries.Count);
    }

    [Fact]
    public void Missing_assignment_details_for_an_existing_entry_fail_loudly()
    {
        var year = Guid.NewGuid();
        var t = Timetable(year);
        var p = t.AddPeriod("P1", new TimeOnly(8, 0), new TimeOnly(8, 45));
        var first = Teaching(year, Guid.NewGuid());
        t.AddEntry(p.Id, DayOfWeek.Sunday, first, new Dictionary<Guid, TeacherAssignment>());

        Assert.Throws<DomainException>(() =>
            t.AddEntry(p.Id, DayOfWeek.Sunday, Teaching(year, Guid.NewGuid()), new Dictionary<Guid, TeacherAssignment>()));
    }

    [Fact]
    public void Timetable_is_editable_only_while_draft_and_period_in_use_cannot_be_removed()
    {
        var year = Guid.NewGuid();
        var t = Timetable(year);
        var p = t.AddPeriod("P1", new TimeOnly(8, 0), new TimeOnly(8, 45));
        t.AddEntry(p.Id, DayOfWeek.Sunday, Teaching(year, Guid.NewGuid()), new Dictionary<Guid, TeacherAssignment>());

        Assert.Throws<DomainException>(() => t.RemovePeriod(p.Id));
        t.Publish();
        Assert.Throws<DomainException>(() => t.AddPeriod("P2", new TimeOnly(9, 0), new TimeOnly(9, 45)));
        Assert.Throws<DomainException>(t.Publish);
        t.Archive();
        Assert.Equal(TimetableStatus.Archived, t.Status);
    }

    [Fact]
    public void Exam_entry_validates_year_grade_semester_dates_and_times()
    {
        var year = TestData.Year();
        var grade = TestData.Grade();
        var section = TestData.Section(grade.Id);
        var gs = TestData.GradeSubject(year.Id, grade.Id);
        var semester = year.GetSemester(Domain.Academic.Enums.SemesterName.First)!;
        var date = new DateOnly(2026, 12, 20);

        var entry = ExamScheduleEntry.Create(semester, gs, section, date, new TimeOnly(9, 0), new TimeOnly(11, 0));
        Assert.Equal(semester.Id, entry.SemesterId);

        Assert.Throws<DomainException>(() => ExamScheduleEntry.Create(semester, gs, section, date, new TimeOnly(11, 0), new TimeOnly(9, 0)));
        Assert.Throws<DomainException>(() => ExamScheduleEntry.Create(semester, gs, section, date, new TimeOnly(9, 0), new TimeOnly(9, 0)));
        Assert.Throws<DomainException>(() => ExamScheduleEntry.Create(semester, gs, section, new DateOnly(2027, 3, 1), new TimeOnly(9, 0), new TimeOnly(11, 0)));
        Assert.Throws<DomainException>(() => ExamScheduleEntry.Create(semester, TestData.GradeSubject(Guid.NewGuid(), grade.Id), section, date, new TimeOnly(9, 0), new TimeOnly(11, 0)));
        Assert.Throws<DomainException>(() => ExamScheduleEntry.Create(semester, gs, TestData.Section(Guid.NewGuid()), date, new TimeOnly(9, 0), new TimeOnly(11, 0)));
    }

    // ---- learning ----

    [Fact]
    public void Unit_lessons_and_materials_keep_contiguous_display_order()
    {
        var unit = Unit.Create(Guid.NewGuid(), "Unit 1", null, 1);
        var l1 = unit.AddLesson("L1");
        var l2 = unit.AddLesson("L2");
        var l3 = unit.AddLesson("L3");
        Assert.Equal([1, 2, 3], unit.Lessons.Select(l => l.DisplayOrder));

        unit.ReorderLessons([l3.Id, l1.Id, l2.Id]);
        Assert.Equal(["L3", "L1", "L2"], unit.Lessons.Select(l => l.Title));
        Assert.Throws<DomainException>(() => unit.ReorderLessons([l1.Id, l2.Id]));

        unit.RemoveLesson(l3.Id);
        Assert.Equal([1, 2], unit.Lessons.Select(l => l.DisplayOrder));

        var m1 = l1.AddMaterial(Guid.NewGuid(), "Slides");
        var m2 = l1.AddMaterial(Guid.NewGuid(), "Worksheet");
        l1.ReorderMaterials([m2.Id, m1.Id]);
        Assert.Equal(["Worksheet", "Slides"], l1.Materials.Select(m => m.DisplayName));
        Assert.Throws<DomainException>(() => l1.AddMaterial(m1.FileAssetId, "dup"));
    }

    [Fact]
    public void Students_see_only_published_lessons_of_published_units()
    {
        var unit = Unit.Create(Guid.NewGuid(), "Unit 1", null, 1);
        var published = unit.AddLesson("Visible");
        var draft = unit.AddLesson("Draft");
        var hidden = unit.AddLesson("Hidden");
        published.Publish();
        hidden.Hide();

        Assert.Empty(unit.GetStudentVisibleLessons()); // unit still draft
        unit.Publish();
        Assert.Equal([published], unit.GetStudentVisibleLessons());
        unit.Hide();
        Assert.Empty(unit.GetStudentVisibleLessons());
        Assert.NotNull(draft);
    }

    // ---- files ----

    [Fact]
    public void FileAsset_validates_metadata_and_lifecycle()
    {
        var user = Guid.NewGuid();
        var file = FileAsset.Register("report.pdf", "2026/09/abc123", "application/pdf", 1024, user, TestData.Now);
        Assert.Equal(FileAssetStatus.Pending, file.Status);
        Assert.False(file.IsAvailable);

        file.MarkAvailable();
        Assert.True(file.IsAvailable);
        Assert.Throws<DomainException>(file.Reject);
        file.MarkDeleted();
        Assert.Throws<DomainException>(file.MarkDeleted);
    }

    [Theory]
    [InlineData("", "key", "text/plain", 1)]
    [InlineData("a.txt", "", "text/plain", 1)]
    [InlineData("a.txt", "key", "plain", 1)]
    [InlineData("a.txt", "key", "text/plain", 0)]
    [InlineData("a.txt", "key", "text/plain", -5)]
    [InlineData("../a.txt", "key", "text/plain", 1)]
    [InlineData("a.txt", "/etc/passwd", "text/plain", 1)]
    [InlineData("a.txt", "C:/files/a", "text/plain", 1)]
    [InlineData("a.txt", "x/../../y", "text/plain", 1)]
    public void FileAsset_rejects_invalid_metadata(string name, string key, string contentType, long size)
        => Assert.Throws<DomainException>(() => FileAsset.Register(name, key, contentType, size, Guid.NewGuid(), TestData.Now));
}
