using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Communication.Entities;

/// <summary>A message in a <see cref="Conversation"/>. Content is immutable once sent.</summary>
public sealed class Message : BaseEntity
{
    private readonly List<MessageAttachment> _attachments = [];

    public Guid ConversationId { get; private set; }
    public Guid SenderUserId { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public DateTimeOffset SentAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public IReadOnlyCollection<MessageAttachment> Attachments => _attachments.AsReadOnly();

    private Message() { }

    internal Message(Guid conversationId, Guid senderUserId, string? content, IReadOnlyCollection<Guid> fileAssetIds,
        DateTimeOffset sentAt)
    {
        Guard.That(fileAssetIds.Distinct().Count() == fileAssetIds.Count, "The same file cannot be attached twice.");
        Content = Guard.Text(content ?? string.Empty, nameof(content), 4000);
        Guard.That(Content.Length > 0 || fileAssetIds.Count > 0, "A message needs content or at least one attachment.");

        ConversationId = conversationId;
        SenderUserId = Guard.NotEmpty(senderUserId, nameof(senderUserId));
        SentAt = sentAt;
        foreach (var fileId in fileAssetIds) _attachments.Add(new MessageAttachment(Id, fileId));
    }

    /// <summary>Marks the message read by its recipient. Idempotent; the sender cannot mark their own message read.</summary>
    public void MarkAsRead(Guid readerUserId, DateTimeOffset now)
    {
        Guard.NotEmpty(readerUserId, nameof(readerUserId));
        Guard.That(readerUserId != SenderUserId, "A sender cannot mark their own message as read.");
        ReadAt ??= now;
    }
}
