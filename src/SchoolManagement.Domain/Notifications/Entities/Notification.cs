using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Notifications.Enums;

namespace SchoolManagement.Domain.Notifications.Entities;

/// <summary>
/// In-app notification owned by exactly one recipient user. Only the recipient can mark it as read.
/// RelatedEntityId and RelatedEntityType are either both set or both null.
/// </summary>
public sealed class Notification : BaseAuditableEntity
{
    public Guid RecipientUserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationType Type { get; private set; }
    public Guid? RelatedEntityId { get; private set; }
    public string? RelatedEntityType { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt.HasValue;

    private Notification() { }

    public static Notification Create(Guid recipientUserId, string title, string message, NotificationType type,
        DateTimeOffset createdAt, Guid? relatedEntityId = null, string? relatedEntityType = null)
    {
        var relatedType = Guard.Optional(relatedEntityType, nameof(relatedEntityType), 100);
        Guard.That(relatedEntityId is null == relatedType is null,
            "The related entity id and type must be provided together.");
        Guard.That(relatedEntityId != Guid.Empty, "The related entity id must not be empty.");

        return new Notification
        {
            RecipientUserId = Guard.NotEmpty(recipientUserId, nameof(recipientUserId)),
            Title = Guard.NotBlank(title, nameof(title), 200),
            Message = Guard.NotBlank(message, nameof(message), 1000),
            Type = Guard.DefinedEnum(type, nameof(type)),
            RelatedEntityId = relatedEntityId,
            RelatedEntityType = relatedType,
            CreatedAt = createdAt
        };
    }

    /// <summary>Idempotent: the first read time is kept.</summary>
    public void MarkAsRead(Guid userId, DateTimeOffset now)
    {
        Guard.That(userId == RecipientUserId, "Only the recipient can mark a notification as read.");
        ReadAt ??= now;
    }
}
