using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Communication.Entities;

public sealed class AnnouncementAttachment : BaseEntity
{
    public Guid AnnouncementId { get; private set; }
    public Guid FileAssetId { get; private set; }

    private AnnouncementAttachment() { }

    internal AnnouncementAttachment(Guid announcementId, Guid fileAssetId)
    {
        AnnouncementId = announcementId;
        FileAssetId = Guard.NotEmpty(fileAssetId, nameof(fileAssetId));
    }
}
