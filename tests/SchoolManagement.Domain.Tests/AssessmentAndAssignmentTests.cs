using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Assessment.Entities;
using SchoolManagement.Domain.Assignments.Entities;
using SchoolManagement.Domain.Assignments.Enums;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Entities;
using SchoolManagement.Domain.Teachers.Entities;

namespace SchoolManagement.Domain.Tests;

public class AssessmentAndAssignmentTests
{
    private sealed record Ctx(AcademicYear Year, Grade Grade, Section Section, GradeSubject GradeSubject,
        StudentEnrollment Enrollment, TeacherAssignment Teaching);

    private static Ctx Context()
    {
        var year = TestData.Year(activate: true);
        var grade = TestData.Grade();
        var section = TestData.Section(grade.Id);
        var gs = TestData.GradeSubject(year.Id, grade.Id);
        return new Ctx(year, grade, section, gs, TestData.Enrollment(year, section),
            TeacherAssignment.CreateSubjectTeacher(Guid.NewGuid(), section, gs));
    }

    private static StudentSubjectResult NewResult(Ctx c)
        => StudentSubjectResult.Create(c.Enrollment, c.Section, c.GradeSubject, c.Year.GetSemester(Domain.Academic.Enums.SemesterName.First)!);

    // ---- marks ----

    [Fact]
    public void Result_accepts_marks_within_ranges_and_computes_total_of_100()
    {
        var result = NewResult(Context());
        result.UpdateMidtermMark(30m, TestData.UserId, TestData.Now);
        result.UpdateParticipationMark(20m, TestData.UserId, TestData.Now);
        result.UpdateFinalMark(50m, TestData.UserId, TestData.Now);

        Assert.Equal(StudentSubjectResult.MaxTotal, result.Total);
        Assert.Equal(100m, result.Total);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(30.01)]
    public void Midterm_mark_is_limited_to_0_30(double mark)
        => Assert.Throws<DomainException>(() => NewResult(Context()).UpdateMidtermMark((decimal)mark, TestData.UserId, TestData.Now));

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    public void Participation_mark_is_limited_to_0_20(int mark)
        => Assert.Throws<DomainException>(() => NewResult(Context()).UpdateParticipationMark(mark, TestData.UserId, TestData.Now));

    [Theory]
    [InlineData(-1)]
    [InlineData(51)]
    public void Final_mark_is_limited_to_0_50(int mark)
        => Assert.Throws<DomainException>(() => NewResult(Context()).UpdateFinalMark(mark, TestData.UserId, TestData.Now));

    [Fact]
    public void Mark_change_is_stamped_and_invalid_change_leaves_state_untouched()
    {
        var result = NewResult(Context());
        var editor = Guid.NewGuid();
        result.UpdateMidtermMark(12.5m, editor, TestData.Now);

        Assert.Equal(editor, result.LastModifiedByUserId);
        Assert.Equal(TestData.Now, result.LastModifiedAt);
        Assert.Throws<DomainException>(() => result.UpdateMidtermMark(99m, Guid.NewGuid(), TestData.Now.AddDays(1)));
        Assert.Equal(12.5m, result.MidtermMark);
        Assert.Equal(editor, result.LastModifiedByUserId);
    }

    [Fact]
    public void Result_requires_enrollment_grade_subject_and_semester_to_agree()
    {
        var c = Context();
        var semester = c.Year.GetSemester(Domain.Academic.Enums.SemesterName.First)!;
        var otherYearSemester = TestData.Year().GetSemester(Domain.Academic.Enums.SemesterName.First)!;
        var otherGradeSubject = TestData.GradeSubject(c.Year.Id, Guid.NewGuid());

        Assert.Throws<DomainException>(() => StudentSubjectResult.Create(c.Enrollment, c.Section, c.GradeSubject, otherYearSemester));
        Assert.Throws<DomainException>(() => StudentSubjectResult.Create(c.Enrollment, c.Section, otherGradeSubject, semester));
        Assert.Throws<DomainException>(() => StudentSubjectResult.Create(c.Enrollment, TestData.Section(c.Grade.Id), c.GradeSubject, semester));
    }

    // ---- assignments & submissions ----

    private static readonly DateTimeOffset Due = TestData.Now.AddDays(7);

    private static Assignment PublishedAssignment(Ctx c)
    {
        var a = Assignment.Create(c.Section, c.GradeSubject, c.Teaching, "Homework 1", "Do it", Due, TestData.Now);
        a.Publish();
        return a;
    }

    [Fact]
    public void Assignment_must_match_section_subject_and_teacher_assignment()
    {
        var c = Context();
        var homeroom = TeacherAssignment.CreateHomeroom(Guid.NewGuid(), c.Year.Id, c.Section);
        var otherSection = TestData.Section(c.Grade.Id, "B");

        Assert.Equal(AssignmentStatus.Draft, Assignment.Create(c.Section, c.GradeSubject, c.Teaching, "T", "", Due, TestData.Now).Status);
        Assert.Throws<DomainException>(() => Assignment.Create(c.Section, c.GradeSubject, homeroom, "T", "", Due, TestData.Now));
        Assert.Throws<DomainException>(() => Assignment.Create(otherSection, c.GradeSubject, c.Teaching, "T", "", Due, TestData.Now));
        Assert.Throws<DomainException>(() => Assignment.Create(c.Section, c.GradeSubject, c.Teaching, "", "", Due, TestData.Now));
        Assert.Throws<DomainException>(() => Assignment.Create(c.Section, c.GradeSubject, c.Teaching, "T", "", TestData.Now, TestData.Now));
    }

    [Fact]
    public void Attempts_are_numbered_sequentially_and_all_are_preserved()
    {
        var c = Context();
        var assignment = PublishedAssignment(c);
        var submission = AssignmentSubmission.Create(assignment, c.Enrollment, TestData.Now);

        var first = submission.Submit(assignment, "v1", null, TestData.Now);
        var second = submission.Submit(assignment, "v2", [Guid.NewGuid()], TestData.Now.AddHours(1));
        var third = submission.Submit(assignment, "v3", null, TestData.Now.AddHours(2));

        Assert.Equal([1, 2, 3], new[] { first.AttemptNumber, second.AttemptNumber, third.AttemptNumber });
        Assert.Equal(3, submission.Attempts.Count);
        Assert.Same(third, submission.CurrentAttempt);
        Assert.Single(second.Attachments);
    }

    [Fact]
    public void Submission_is_rejected_after_the_due_date_but_accepted_at_it()
    {
        var c = Context();
        var assignment = PublishedAssignment(c);
        var submission = AssignmentSubmission.Create(assignment, c.Enrollment, TestData.Now);

        submission.Submit(assignment, "on time", null, Due);
        Assert.Throws<DomainException>(() => submission.Submit(assignment, "late", null, Due.AddSeconds(1)));
        Assert.Single(submission.Attempts);
    }

    [Fact]
    public void Submission_requires_published_assignment_and_content()
    {
        var c = Context();
        var draft = Assignment.Create(c.Section, c.GradeSubject, c.Teaching, "T", "", Due, TestData.Now);
        Assert.False(draft.AcceptsSubmissions(TestData.Now));

        var published = PublishedAssignment(c);
        var submission = AssignmentSubmission.Create(published, c.Enrollment, TestData.Now);
        Assert.Throws<DomainException>(() => submission.Submit(published, "  ", null, TestData.Now));
        Assert.Throws<DomainException>(() => submission.Submit(published, "x", [Guid.Empty], TestData.Now));
        var dup = Guid.NewGuid();
        Assert.Throws<DomainException>(() => submission.Submit(published, "x", [dup, dup], TestData.Now));

        published.Close();
        Assert.Throws<DomainException>(() => submission.Submit(published, "x", null, TestData.Now));
        Assert.Empty(submission.Attempts);
    }

    [Fact]
    public void Only_students_enrolled_in_the_assignments_section_and_year_can_submit()
    {
        var c = Context();
        var assignment = PublishedAssignment(c);
        var otherSection = TestData.Enrollment(c.Year, TestData.Section(c.Grade.Id, "B"));
        var otherYear = TestData.Enrollment(TestData.Year(activate: true), c.Section);
        var withdrawn = TestData.Enrollment(c.Year, c.Section);
        withdrawn.Withdraw();

        Assert.Throws<DomainException>(() => AssignmentSubmission.Create(assignment, otherSection, TestData.Now));
        Assert.Throws<DomainException>(() => AssignmentSubmission.Create(assignment, otherYear, TestData.Now));
        Assert.Throws<DomainException>(() => AssignmentSubmission.Create(assignment, withdrawn, TestData.Now));
    }

    [Fact]
    public void Submission_cannot_be_used_for_a_different_assignment()
    {
        var c = Context();
        var a1 = PublishedAssignment(c);
        var a2 = PublishedAssignment(c);
        var submission = AssignmentSubmission.Create(a1, c.Enrollment, TestData.Now);
        Assert.Throws<DomainException>(() => submission.Submit(a2, "x", null, TestData.Now));
    }
}
