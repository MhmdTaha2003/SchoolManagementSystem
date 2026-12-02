using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Communication.Entities;

public sealed class MessageAttachment : BaseEntity
{
    public Guid MessageId { get; private set; }
    public Guid FileAssetId { get; private set; }

    private MessageAttachment() { }

    internal MessageAttachment(Guid messageId, Guid fileAssetId)
    {
        MessageId = messageId;
        FileAssetId = Guard.NotEmpty(fileAssetId, nameof(fileAssetId));
    }
}
