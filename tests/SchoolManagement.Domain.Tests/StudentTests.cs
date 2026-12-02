using SchoolManagement.Domain.Academic.Entities;
using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Entities;
using SchoolManagement.Domain.Students.Enums;

namespace SchoolManagement.Domain.Tests;

public class StudentTests
{
    [Fact]
    public void Student_requires_valid_identity_data()
    {
        Assert.Throws<DomainException>(() => Student.Create("", "A", "B", new DateOnly(2015, 1, 1), Gender.Male));
        Assert.Throws<DomainException>(() => Student.Create("S1", "A", "B", default, Gender.Male));
        Assert.Throws<DomainException>(() => Student.Create("S1", "A", "B", new DateOnly(2015, 1, 1), Gender.Male, email: "not-an-email"));
    }

    [Fact]
    public void Student_can_be_linked_to_one_user_only()
    {
        var student = TestData.Student();
        student.LinkUser(Guid.NewGuid());
        Assert.Throws<DomainException>(() => student.LinkUser(Guid.NewGuid()));
    }

    [Fact]
    public void Enrollment_places_student_in_section_for_the_year()
    {
        var year = TestData.Year(activate: true);
        var section = TestData.Section();
        var student = TestData.Student();

        var enrollment = StudentEnrollment.Enroll(student, year, section, new DateOnly(2026, 9, 1));

        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(student.Id, enrollment.StudentId);
        Assert.Equal(year.Id, enrollment.AcademicYearId);
        Assert.Equal(section.Id, enrollment.SectionId);
    }

    [Fact]
    public void Enrollment_rejects_inactive_student_inactive_section_and_closed_year()
    {
        var year = TestData.Year(activate: true);
        var section = TestData.Section();
        var inactiveStudent = TestData.Student();
        inactiveStudent.Deactivate();
        var inactiveSection = TestData.Section();
        inactiveSection.Deactivate();
        var closedYear = TestData.Year(activate: true);
        closedYear.Close();

        Assert.Throws<DomainException>(() => TestData.Enrollment(year, section, inactiveStudent));
        Assert.Throws<DomainException>(() => TestData.Enrollment(year, inactiveSection));
        Assert.Throws<DomainException>(() => TestData.Enrollment(closedYear, section));
    }

    [Fact]
    public void Transfer_updates_section_and_keeps_history_atomically_in_the_aggregate()
    {
        var year = TestData.Year(activate: true);
        var gradeId = Guid.NewGuid();
        var a = TestData.Section(gradeId, "A");
        var b = TestData.Section(gradeId, "B");
        var enrollment = TestData.Enrollment(year, a);

        var transfer = enrollment.TransferToSection(a, b, new DateOnly(2026, 10, 1), "Parent request", TestData.Now);

        Assert.Equal(b.Id, enrollment.SectionId);
        Assert.Equal(a.Id, transfer.FromSectionId);
        Assert.Equal(b.Id, transfer.ToSectionId);
        Assert.Single(enrollment.Transfers);
    }

    [Fact]
    public void Transfer_must_stay_within_grade_and_target_a_different_active_section()
    {
        var year = TestData.Year(activate: true);
        var a = TestData.Section(Guid.NewGuid(), "A");
        var otherGrade = TestData.Section(Guid.NewGuid(), "B");
        var inactive = TestData.Section(a.GradeId, "C");
        inactive.Deactivate();
        var enrollment = TestData.Enrollment(year, a);
        var date = new DateOnly(2026, 10, 1);

        Assert.Throws<DomainException>(() => enrollment.TransferToSection(a, otherGrade, date, null, TestData.Now));
        Assert.Throws<DomainException>(() => enrollment.TransferToSection(a, a, date, null, TestData.Now));
        Assert.Throws<DomainException>(() => enrollment.TransferToSection(a, inactive, date, null, TestData.Now));
        Assert.Equal(a.Id, enrollment.SectionId);
        Assert.Empty(enrollment.Transfers);
    }

    [Fact]
    public void Withdrawn_enrollment_cannot_be_transferred_or_completed()
    {
        var year = TestData.Year(activate: true);
        var gradeId = Guid.NewGuid();
        var a = TestData.Section(gradeId, "A");
        var b = TestData.Section(gradeId, "B");
        var enrollment = TestData.Enrollment(year, a);
        enrollment.Withdraw();

        Assert.Throws<DomainException>(() => enrollment.TransferToSection(a, b, new DateOnly(2026, 10, 1), null, TestData.Now));
        Assert.Throws<DomainException>(enrollment.Complete);
    }

    [Fact]
    public void Promotion_moves_to_next_grade_and_repetition_stays_in_the_same_grade()
    {
        var student = TestData.Student();
        var year1 = TestData.Year(activate: true);
        var year2 = TestData.Year(activate: true);
        var g5 = TestData.Grade(5);
        var g6 = TestData.Grade(6);
        var from = TestData.Enrollment(year1, TestData.Section(g5.Id), student);
        var to = TestData.Enrollment(year2, TestData.Section(g6.Id), student);
        var decider = Guid.NewGuid();

        var promoted = StudentPromotion.Decide(from, g5, to, g6, PromotionDecision.Promoted, new DateOnly(2027, 6, 30), null, decider);
        Assert.Equal(PromotionDecision.Promoted, promoted.Decision);
        Assert.Equal(from.Id, promoted.FromEnrollmentId);

        Assert.Throws<DomainException>(() =>
            StudentPromotion.Decide(from, g5, to, g6, PromotionDecision.Repeated, new DateOnly(2027, 6, 30), null, decider));
        Assert.Throws<DomainException>(() =>
            StudentPromotion.Decide(from, g5, to, g5, PromotionDecision.Promoted, new DateOnly(2027, 6, 30), null, decider));
    }

    [Fact]
    public void Promotion_requires_same_student_and_different_years()
    {
        var year = TestData.Year(activate: true);
        var g5 = TestData.Grade(5);
        var g6 = TestData.Grade(6);
        var from = TestData.Enrollment(year, TestData.Section(g5.Id));
        var otherStudent = TestData.Enrollment(TestData.Year(activate: true), TestData.Section(g6.Id));
        var sameYear = TestData.Enrollment(year, TestData.Section(g6.Id), TestData.Student());

        Assert.Throws<DomainException>(() =>
            StudentPromotion.Decide(from, g5, otherStudent, g6, PromotionDecision.Promoted, new DateOnly(2027, 6, 30), null, Guid.NewGuid()));
        Assert.Throws<DomainException>(() =>
            StudentPromotion.Decide(from, g5, sameYear, g6, PromotionDecision.Promoted, new DateOnly(2027, 6, 30), null, Guid.NewGuid()));
    }
}
