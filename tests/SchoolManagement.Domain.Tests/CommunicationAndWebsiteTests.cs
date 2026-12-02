using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Communication.Entities;
using SchoolManagement.Domain.Communication.Enums;
using SchoolManagement.Domain.Notifications.Entities;
using SchoolManagement.Domain.Notifications.Enums;
using SchoolManagement.Domain.Teachers.Entities;
using SchoolManagement.Domain.Website.Entities;

namespace SchoolManagement.Domain.Tests;

public class CommunicationAndWebsiteTests
{
    private static Announcement NewAnnouncement(AnnouncementType type)
        => Announcement.Create("Title", "Body", TestData.UserId, type, TestData.Now);

    [Fact]
    public void Class_announcements_target_only_sections()
    {
        var a = NewAnnouncement(AnnouncementType.Class);
        var section = Guid.NewGuid();
        var target = a.AddSectionTarget(section);

        Assert.Equal(AnnouncementTargetType.Section, target.TargetType);
        Assert.Equal(section, target.SectionId);
        Assert.Null(target.GradeSubjectId);
        Assert.Null(target.Role);
        Assert.Throws<DomainException>(() => a.AddGradeSubjectTarget(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => a.AddRoleTarget(UserRole.Student));
        Assert.Throws<DomainException>(a.AddWholeSchoolTarget);
        Assert.Throws<DomainException>(() => a.AddSectionTarget(section)); // duplicate
    }

    [Fact]
    public void Subject_announcements_target_only_grade_subjects()
    {
        var a = NewAnnouncement(AnnouncementType.Subject);
        var target = a.AddGradeSubjectTarget(Guid.NewGuid());

        Assert.Equal(AnnouncementTargetType.GradeSubject, target.TargetType);
        Assert.Null(target.SectionId);
        Assert.Throws<DomainException>(() => a.AddSectionTarget(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => a.AddRoleTarget(UserRole.Teacher));
    }

    [Fact]
    public void School_announcements_target_whole_school_or_roles_but_not_both()
    {
        var wholeSchool = NewAnnouncement(AnnouncementType.School);
        var t = wholeSchool.AddWholeSchoolTarget();
        Assert.Null(t.Role);
        Assert.Throws<DomainException>(() => wholeSchool.AddRoleTarget(UserRole.Student));

        var byRole = NewAnnouncement(AnnouncementType.School);
        byRole.AddRoleTarget(UserRole.Student);
        byRole.AddRoleTarget(UserRole.Teacher);
        Assert.Throws<DomainException>(() => byRole.AddRoleTarget(UserRole.Student));
        Assert.Throws<DomainException>(byRole.AddWholeSchoolTarget);
        Assert.Throws<DomainException>(() => byRole.AddSectionTarget(Guid.NewGuid()));
    }

    [Fact]
    public void Announcement_needs_a_target_to_publish_and_keeps_first_publication_time()
    {
        var a = NewAnnouncement(AnnouncementType.School);
        Assert.Throws<DomainException>(() => a.Publish(TestData.Now));

        a.AddWholeSchoolTarget();
        a.Publish(TestData.Now);
        a.Hide();
        a.Publish(TestData.Now.AddDays(1));

        Assert.Equal(PublicationStatus.Published, a.Status);
        Assert.Equal(TestData.Now, a.PublishedAt);
    }

    [Fact]
    public void Published_announcement_keeps_at_least_one_target()
    {
        var a = NewAnnouncement(AnnouncementType.Class);
        var t = a.AddSectionTarget(Guid.NewGuid());
        a.Publish(TestData.Now);
        Assert.Throws<DomainException>(() => a.RemoveTarget(t.Id));
    }

    [Fact]
    public void Conversation_allows_only_its_own_participants_to_send()
    {
        var student = TestData.Student(withUser: true);
        var teacher = Teacher.Create("E1", "T", "T", "t@s.edu", new DateOnly(2020, 1, 1));
        teacher.LinkUser(Guid.NewGuid());
        var conversation = Conversation.Start(student, teacher, TestData.Now);

        var m1 = conversation.SendAsStudent(student, "Hello", null, TestData.Now);
        var m2 = conversation.SendAsTeacher(teacher, "Hi", [Guid.NewGuid()], TestData.Now);

        Assert.Equal(student.UserId, m1.SenderUserId);
        Assert.Equal(teacher.UserId, m2.SenderUserId);
        Assert.Throws<DomainException>(() => conversation.SendAsStudent(TestData.Student(withUser: true), "x", null, TestData.Now));
        Assert.Throws<DomainException>(() => conversation.SendAsTeacher(
            Teacher.Create("E2", "O", "O", "o@s.edu", new DateOnly(2020, 1, 1)), "x", null, TestData.Now));
        Assert.Throws<DomainException>(() => conversation.SendAsStudent(student, " ", null, TestData.Now));
        Assert.Equal(2, conversation.Messages.Count);
    }

    [Fact]
    public void Message_read_receipt_is_for_the_recipient_only_and_idempotent()
    {
        var student = TestData.Student(withUser: true);
        var teacher = Teacher.Create("E1", "T", "T", "t@s.edu", new DateOnly(2020, 1, 1));
        teacher.LinkUser(Guid.NewGuid());
        var conversation = Conversation.Start(student, teacher, TestData.Now);
        var message = conversation.SendAsStudent(student, "Hello", null, TestData.Now);

        Assert.Throws<DomainException>(() => conversation.MarkMessageAsRead(message.Id, student.UserId!.Value, TestData.Now));
        conversation.MarkMessageAsRead(message.Id, teacher.UserId!.Value, TestData.Now);
        conversation.MarkMessageAsRead(message.Id, teacher.UserId!.Value, TestData.Now.AddHours(1));
        Assert.Equal(TestData.Now, message.ReadAt);
    }

    [Fact]
    public void Conversation_cannot_start_with_inactive_participants()
    {
        var student = TestData.Student();
        student.Deactivate();
        var teacher = Teacher.Create("E1", "T", "T", "t@s.edu", new DateOnly(2020, 1, 1));
        Assert.Throws<DomainException>(() => Conversation.Start(student, teacher, TestData.Now));
    }

    [Fact]
    public void Notification_can_be_read_only_by_its_recipient()
    {
        var recipient = Guid.NewGuid();
        var n = Notification.Create(recipient, "New homework", "Maths", NotificationType.Assignment, TestData.Now,
            Guid.NewGuid(), "Assignment");
        Assert.False(n.IsRead);

        Assert.Throws<DomainException>(() => n.MarkAsRead(Guid.NewGuid(), TestData.Now));
        n.MarkAsRead(recipient, TestData.Now);
        n.MarkAsRead(recipient, TestData.Now.AddHours(1));
        Assert.Equal(TestData.Now, n.ReadAt);
    }

    [Fact]
    public void Notification_related_entity_fields_go_together()
    {
        Assert.Throws<DomainException>(() =>
            Notification.Create(Guid.NewGuid(), "t", "m", NotificationType.Message, TestData.Now, Guid.NewGuid(), null));
        Assert.Throws<DomainException>(() =>
            Notification.Create(Guid.NewGuid(), "t", "m", NotificationType.Message, TestData.Now, null, "Message"));
        Assert.Throws<DomainException>(() =>
            Notification.Create(Guid.Empty, "t", "m", NotificationType.Message, TestData.Now));
    }

    // ---- website ----

    [Fact]
    public void WebsiteMedia_belongs_to_exactly_one_parent()
    {
        var file = Guid.NewGuid();
        var onPage = WebsiteMedia.ForPage(file, Guid.NewGuid(), "نص", "alt");
        var onNews = WebsiteMedia.ForNewsArticle(file, Guid.NewGuid());

        Assert.NotNull(onPage.WebsitePageId);
        Assert.Null(onPage.NewsArticleId);
        Assert.Null(onNews.WebsitePageId);
        Assert.NotNull(onNews.NewsArticleId);
        Assert.Throws<DomainException>(() => WebsiteMedia.ForPage(file, Guid.Empty));
        Assert.Throws<DomainException>(() => WebsiteMedia.ForNewsArticle(file, Guid.Empty));
        Assert.Throws<DomainException>(() => WebsiteMedia.ForPage(Guid.Empty, Guid.NewGuid()));
    }

    [Theory]
    [InlineData("about-us", true)]
    [InlineData("About-Us", true)]
    [InlineData("contact", true)]
    [InlineData("a b", false)]
    [InlineData("-bad", false)]
    [InlineData("bad--slug", false)]
    [InlineData("under_score", false)]
    [InlineData("", false)]
    public void WebsitePage_slug_is_validated_and_lowercased(string slug, bool valid)
    {
        if (valid)
            Assert.Equal(slug.ToLowerInvariant(), WebsitePage.Create(slug, "ع", "T", "", "", TestData.Now).Slug);
        else
            Assert.Throws<DomainException>(() => WebsitePage.Create(slug, "ع", "T", "", "", TestData.Now));
    }

    [Fact]
    public void News_article_keeps_its_first_publication_time()
    {
        var article = NewsArticle.Create("ع", "T", "ب", "B", TestData.Now);
        article.Publish(TestData.Now);
        article.Hide();
        article.Publish(TestData.Now.AddDays(3));
        Assert.Equal(TestData.Now, article.PublishedAt);
        Assert.Throws<DomainException>(() => NewsArticle.Create("", "T", "ب", "B", TestData.Now));
    }
}
