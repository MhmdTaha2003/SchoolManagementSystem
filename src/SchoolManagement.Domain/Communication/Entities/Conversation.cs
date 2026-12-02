using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Entities;
using SchoolManagement.Domain.Teachers.Entities;

namespace SchoolManagement.Domain.Communication.Entities;

/// <summary>
/// One-to-one conversation between a student and a teacher (no group chats). The sender is verified against the
/// participant objects so a message can only be sent by the conversation's student or teacher.
/// Application/database: the "academic connection" between the two (e.g. the student's section is taught by the
/// teacher) needs queries; unique (StudentId, TeacherId); reading the messages as the recipient must be authorised in
/// Application, and Admin inspection must be written to the audit log there. For long conversations the Application
/// layer may page <see cref="Message"/> separately instead of loading the whole aggregate.
/// </summary>
public sealed class Conversation : BaseAuditableEntity
{
    private readonly List<Message> _messages = [];

    public Guid StudentId { get; private set; }
    public Guid TeacherId { get; private set; }
    public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

    private Conversation() { }

    public static Conversation Start(Student student, Teacher teacher, DateTimeOffset createdAt)
    {
        Guard.That(student.IsActive, "An inactive student cannot start a conversation.");
        Guard.That(teacher.IsActive, "An inactive teacher cannot start a conversation.");
        return new Conversation { StudentId = student.Id, TeacherId = teacher.Id, CreatedAt = createdAt };
    }

    public Message SendAsStudent(Student student, string? content, IEnumerable<Guid>? fileAssetIds, DateTimeOffset sentAt)
    {
        Guard.That(student.Id == StudentId, "The student is not a participant in this conversation.");
        Guard.That(student.IsActive, "An inactive student cannot send messages.");
        var userId = student.UserId ?? throw new DomainException("The student has no user account.");
        return Send(userId, content, fileAssetIds, sentAt);
    }

    public Message SendAsTeacher(Teacher teacher, string? content, IEnumerable<Guid>? fileAssetIds, DateTimeOffset sentAt)
    {
        Guard.That(teacher.Id == TeacherId, "The teacher is not a participant in this conversation.");
        Guard.That(teacher.IsActive, "An inactive teacher cannot send messages.");
        var userId = teacher.UserId ?? throw new DomainException("The teacher has no user account.");
        return Send(userId, content, fileAssetIds, sentAt);
    }

    public void MarkMessageAsRead(Guid messageId, Guid readerUserId, DateTimeOffset now)
    {
        var message = _messages.FirstOrDefault(m => m.Id == messageId)
                      ?? throw new DomainException("The message was not found in this conversation.");
        message.MarkAsRead(readerUserId, now);
    }

    private Message Send(Guid senderUserId, string? content, IEnumerable<Guid>? fileAssetIds, DateTimeOffset sentAt)
    {
        var message = new Message(Id, senderUserId, content, (fileAssetIds ?? []).ToList(), sentAt);
        _messages.Add(message);
        return message;
    }
}
