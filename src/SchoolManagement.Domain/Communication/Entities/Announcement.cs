using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Communication.Enums;

namespace SchoolManagement.Domain.Communication.Entities;

/// <summary>
/// Aggregate root for announcements with their targets and attachments.
/// Class announcements target sections, Subject announcements target grade subjects, School announcements target the
/// whole school or roles (WholeSchool cannot be combined with other targets). Publishing needs at least one target.
/// Application must check the author's authority over the targeted section/grade subject and that attachments are
/// Available files.
/// </summary>
public sealed class Announcement : BaseAuditableEntity
{
    private readonly List<AnnouncementTarget> _targets = [];
    private readonly List<AnnouncementAttachment> _attachments = [];

    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public Guid CreatedByUserId { get; private set; }
    public AnnouncementType Type { get; private set; }
    public PublicationStatus Status { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public IReadOnlyCollection<AnnouncementTarget> Targets => _targets.AsReadOnly();
    public IReadOnlyCollection<AnnouncementAttachment> Attachments => _attachments.AsReadOnly();

    private Announcement() { }

    public static Announcement Create(string title, string body, Guid createdByUserId, AnnouncementType type,
        DateTimeOffset createdAt) => new()
    {
        Title = Guard.NotBlank(title, nameof(title), 200),
        Body = Guard.NotBlank(body, nameof(body), 8000),
        CreatedByUserId = Guard.NotEmpty(createdByUserId, nameof(createdByUserId)),
        Type = Guard.DefinedEnum(type, nameof(type)),
        Status = PublicationStatus.Draft,
        CreatedAt = createdAt
    };

    public void UpdateContent(string title, string body)
    {
        Title = Guard.NotBlank(title, nameof(title), 200);
        Body = Guard.NotBlank(body, nameof(body), 8000);
    }

    public AnnouncementTarget AddWholeSchoolTarget()
    {
        Guard.That(Type == AnnouncementType.School, "Only school announcements can target the whole school.");
        Guard.That(_targets.Count == 0, "A whole-school announcement cannot have other targets.");
        return Add(AnnouncementTarget.WholeSchool(Id));
    }

    public AnnouncementTarget AddRoleTarget(UserRole role)
    {
        Guard.That(Type == AnnouncementType.School, "Only school announcements can target a role.");
        Guard.That(_targets.All(t => t.TargetType != AnnouncementTargetType.WholeSchool),
            "A whole-school announcement cannot have other targets.");
        return Add(AnnouncementTarget.ForRole(Id, role));
    }

    public AnnouncementTarget AddSectionTarget(Guid sectionId)
    {
        Guard.That(Type == AnnouncementType.Class, "Only class announcements can target a section.");
        return Add(AnnouncementTarget.ForSection(Id, sectionId));
    }

    public AnnouncementTarget AddGradeSubjectTarget(Guid gradeSubjectId)
    {
        Guard.That(Type == AnnouncementType.Subject, "Only subject announcements can target a grade subject.");
        return Add(AnnouncementTarget.ForGradeSubject(Id, gradeSubjectId));
    }

    public void RemoveTarget(Guid targetId)
    {
        var target = _targets.FirstOrDefault(t => t.Id == targetId)
                     ?? throw new DomainException("The target was not found on this announcement.");
        Guard.That(Status != PublicationStatus.Published || _targets.Count > 1,
            "A published announcement must keep at least one target.");
        _targets.Remove(target);
    }

    public AnnouncementAttachment AddAttachment(Guid fileAssetId)
    {
        Guard.That(_attachments.All(a => a.FileAssetId != fileAssetId), "This file is already attached.");
        var attachment = new AnnouncementAttachment(Id, fileAssetId);
        _attachments.Add(attachment);
        return attachment;
    }

    public void RemoveAttachment(Guid fileAssetId)
    {
        var attachment = _attachments.FirstOrDefault(a => a.FileAssetId == fileAssetId)
                         ?? throw new DomainException("The file is not attached to this announcement.");
        _attachments.Remove(attachment);
    }

    public void Publish(DateTimeOffset now)
    {
        Guard.That(Status != PublicationStatus.Published, "The announcement is already published.");
        Guard.That(_targets.Count > 0, "An announcement needs at least one target before it is published.");
        Status = PublicationStatus.Published;
        PublishedAt ??= now;
    }

    public void Hide()
    {
        Guard.That(Status == PublicationStatus.Published, "Only a published announcement can be hidden.");
        Status = PublicationStatus.Hidden;
    }

    private AnnouncementTarget Add(AnnouncementTarget target)
    {
        Guard.That(!_targets.Any(t => t.IsSameAudienceAs(target)), "This target has already been added.");
        _targets.Add(target);
        return target;
    }
}
