using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Communication.Enums;

namespace SchoolManagement.Domain.Communication.Entities;

/// <summary>
/// Audience of an announcement. Exactly the reference matching <see cref="TargetType"/> is set; all others are null.
/// Created only through <see cref="Announcement"/>, which also checks compatibility with the announcement type.
/// </summary>
public sealed class AnnouncementTarget : BaseEntity
{
    public Guid AnnouncementId { get; private set; }
    public AnnouncementTargetType TargetType { get; private set; }
    public Guid? SectionId { get; private set; }
    public Guid? GradeSubjectId { get; private set; }
    public UserRole? Role { get; private set; }

    private AnnouncementTarget() { }

    internal static AnnouncementTarget WholeSchool(Guid announcementId)
        => new() { AnnouncementId = announcementId, TargetType = AnnouncementTargetType.WholeSchool };

    internal static AnnouncementTarget ForRole(Guid announcementId, UserRole role)
        => new() { AnnouncementId = announcementId, TargetType = AnnouncementTargetType.Role, Role = Guard.DefinedEnum(role, nameof(role)) };

    internal static AnnouncementTarget ForSection(Guid announcementId, Guid sectionId)
        => new() { AnnouncementId = announcementId, TargetType = AnnouncementTargetType.Section, SectionId = Guard.NotEmpty(sectionId, nameof(sectionId)) };

    internal static AnnouncementTarget ForGradeSubject(Guid announcementId, Guid gradeSubjectId)
        => new() { AnnouncementId = announcementId, TargetType = AnnouncementTargetType.GradeSubject, GradeSubjectId = Guard.NotEmpty(gradeSubjectId, nameof(gradeSubjectId)) };

    internal bool IsSameAudienceAs(AnnouncementTarget other)
        => TargetType == other.TargetType && SectionId == other.SectionId
           && GradeSubjectId == other.GradeSubjectId && Role == other.Role;
}
