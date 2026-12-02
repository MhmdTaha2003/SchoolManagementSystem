using SchoolManagement.Domain.Attendance.Entities;
using SchoolManagement.Domain.Attendance.Enums;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Teachers.Entities;
using SchoolManagement.Domain.Teachers.Enums;

namespace SchoolManagement.Domain.Tests;

public class TeacherAndAttendanceTests
{
    [Fact]
    public void Homeroom_assignment_has_no_grade_subject()
    {
        var year = TestData.Year();
        var a = TeacherAssignment.CreateHomeroom(Guid.NewGuid(), year.Id, TestData.Section());

        Assert.Equal(TeacherAssignmentType.HomeroomTeacher, a.AssignmentType);
        Assert.Null(a.GradeSubjectId);
        Assert.True(a.IsActive);
    }

    [Fact]
    public void Subject_assignment_requires_grade_subject_of_the_sections_grade_and_takes_its_year()
    {
        var year = TestData.Year();
        var grade = TestData.Grade();
        var section = TestData.Section(grade.Id);
        var gs = TestData.GradeSubject(year.Id, grade.Id);

        var a = TeacherAssignment.CreateSubjectTeacher(Guid.NewGuid(), section, gs);

        Assert.Equal(TeacherAssignmentType.SubjectTeacher, a.AssignmentType);
        Assert.Equal(gs.Id, a.GradeSubjectId);
        Assert.Equal(year.Id, a.AcademicYearId);

        var otherGradeSubject = TestData.GradeSubject(year.Id, Guid.NewGuid());
        Assert.Throws<DomainException>(() => TeacherAssignment.CreateSubjectTeacher(Guid.NewGuid(), section, otherGradeSubject));
    }

    [Fact]
    public void Subject_assignment_rejects_inactive_grade_subject()
    {
        var year = TestData.Year();
        var grade = TestData.Grade();
        var gs = TestData.GradeSubject(year.Id, grade.Id);
        gs.Deactivate();
        Assert.Throws<DomainException>(() => TeacherAssignment.CreateSubjectTeacher(Guid.NewGuid(), TestData.Section(grade.Id), gs));
    }

    [Fact]
    public void Teacher_requires_valid_email()
    {
        Assert.Throws<DomainException>(() => Teacher.Create("E1", "A", "B", "bad", new DateOnly(2020, 1, 1)));
        Assert.Equal("t@school.edu", Teacher.Create("E1", "A", "B", "t@school.edu", new DateOnly(2020, 1, 1)).Email);
    }

    private static (Domain.Academic.Entities.AcademicYear year, Domain.Academic.Entities.Section section) YearAndSection()
        => (TestData.Year(activate: true), TestData.Section());

    [Fact]
    public void Admin_can_create_session_without_teacher_assignment()
    {
        var (year, section) = YearAndSection();
        var session = AttendanceSession.Create(year.Id, section.Id, new DateOnly(2026, 9, 10), TestData.UserId, TestData.Now);
        Assert.Null(session.RecordedByTeacherAssignmentId);
    }

    [Fact]
    public void Only_a_matching_active_homeroom_assignment_may_be_recorded_as_recorder()
    {
        var (year, section) = YearAndSection();
        var date = new DateOnly(2026, 9, 10);
        var homeroom = TeacherAssignment.CreateHomeroom(Guid.NewGuid(), year.Id, section);
        var otherSectionHomeroom = TeacherAssignment.CreateHomeroom(Guid.NewGuid(), year.Id, TestData.Section());
        var subject = TeacherAssignment.CreateSubjectTeacher(Guid.NewGuid(), section,
            TestData.GradeSubject(year.Id, section.GradeId));
        var inactive = TeacherAssignment.CreateHomeroom(Guid.NewGuid(), year.Id, section);
        inactive.Deactivate();

        var ok = AttendanceSession.Create(year.Id, section.Id, date, TestData.UserId, TestData.Now, homeroom);
        Assert.Equal(homeroom.Id, ok.RecordedByTeacherAssignmentId);
        Assert.Throws<DomainException>(() => AttendanceSession.Create(year.Id, section.Id, date, TestData.UserId, TestData.Now, otherSectionHomeroom));
        Assert.Throws<DomainException>(() => AttendanceSession.Create(year.Id, section.Id, date, TestData.UserId, TestData.Now, subject));
        Assert.Throws<DomainException>(() => AttendanceSession.Create(year.Id, section.Id, date, TestData.UserId, TestData.Now, inactive));
    }

    [Fact]
    public void Record_requires_enrollment_of_the_sessions_section_and_year_and_no_duplicates()
    {
        var (year, section) = YearAndSection();
        var session = AttendanceSession.Create(year.Id, section.Id, new DateOnly(2026, 9, 10), TestData.UserId, TestData.Now);
        var enrollment = TestData.Enrollment(year, section);
        var otherSection = TestData.Enrollment(year, TestData.Section());
        var otherYear = TestData.Enrollment(TestData.Year(activate: true), section);

        session.AddRecord(enrollment, AttendanceStatus.Present);

        Assert.Single(session.Records);
        Assert.Throws<DomainException>(() => session.AddRecord(enrollment, AttendanceStatus.Absent));
        Assert.Throws<DomainException>(() => session.AddRecord(otherSection, AttendanceStatus.Present));
        Assert.Throws<DomainException>(() => session.AddRecord(otherYear, AttendanceStatus.Present));
    }

    [Fact]
    public void Withdrawn_student_cannot_get_a_new_record()
    {
        var (year, section) = YearAndSection();
        var session = AttendanceSession.Create(year.Id, section.Id, new DateOnly(2026, 9, 10), TestData.UserId, TestData.Now);
        var enrollment = TestData.Enrollment(year, section);
        enrollment.Withdraw();
        Assert.Throws<DomainException>(() => session.AddRecord(enrollment, AttendanceStatus.Present));
    }

    [Fact]
    public void Correction_changes_status_and_stamps_who_and_when()
    {
        var (year, section) = YearAndSection();
        var session = AttendanceSession.Create(year.Id, section.Id, new DateOnly(2026, 9, 10), TestData.UserId, TestData.Now);
        var enrollment = TestData.Enrollment(year, section);
        var record = session.AddRecord(enrollment, AttendanceStatus.Absent);
        Assert.Null(record.LastModifiedAt);

        var editor = Guid.NewGuid();
        var at = TestData.Now.AddHours(2);
        session.CorrectRecord(enrollment.Id, AttendanceStatus.Excused, "Doctor note", editor, at);

        Assert.Equal(AttendanceStatus.Excused, record.Status);
        Assert.Equal(editor, record.LastModifiedByUserId);
        Assert.Equal(at, record.LastModifiedAt);
        Assert.Throws<DomainException>(() =>
            session.CorrectRecord(Guid.NewGuid(), AttendanceStatus.Present, null, editor, at));
    }
}
