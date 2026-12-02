using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Files.Enums;

namespace SchoolManagement.Domain.Files.Entities;

/// <summary>
/// Metadata for a stored file. The bytes live in Infrastructure; <see cref="StorageKey"/> is an opaque,
/// relative key (never a physical path). Referenced by id from lesson materials, submission/message/announcement
/// attachments and website media. Size/content-type policy limits (max size, allowed types) belong to Application.
/// </summary>
public sealed class FileAsset : BaseEntity
{
    public string OriginalFileName { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSize { get; private set; }
    public Guid UploadedByUserId { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }
    public FileAssetStatus Status { get; private set; }

    private FileAsset() { }

    public static FileAsset Register(string originalFileName, string storageKey, string contentType, long fileSize,
        Guid uploadedByUserId, DateTimeOffset uploadedAt)
    {
        var name = Guard.NotBlank(originalFileName, nameof(originalFileName), 255);
        Guard.That(name.IndexOfAny(['/', '\\']) < 0, "The file name must not contain path separators.");

        var key = Guard.NotBlank(storageKey, nameof(storageKey), 500);
        Guard.That(!key.StartsWith('/') && !key.StartsWith('\\') && !key.Contains(':') && !key.Contains('\\')
                   && !key.Split('/').Contains(".."),
            "The storage key must be a relative key without drive letters, backslashes or '..' segments.");

        var type = Guard.NotBlank(contentType, nameof(contentType), 150);
        Guard.That(type.Contains('/'), "The content type must look like 'type/subtype'.");
        Guard.That(fileSize > 0, "The file size must be greater than zero.");

        return new FileAsset
        {
            OriginalFileName = name,
            StorageKey = key,
            ContentType = type,
            FileSize = fileSize,
            UploadedByUserId = Guard.NotEmpty(uploadedByUserId, nameof(uploadedByUserId)),
            UploadedAt = uploadedAt,
            Status = FileAssetStatus.Pending
        };
    }

    public bool IsAvailable => Status == FileAssetStatus.Available;

    public void MarkAvailable()
    {
        Guard.That(Status == FileAssetStatus.Pending, "Only a pending file can be marked available.");
        Status = FileAssetStatus.Available;
    }

    public void Reject()
    {
        Guard.That(Status == FileAssetStatus.Pending, "Only a pending file can be rejected.");
        Status = FileAssetStatus.Rejected;
    }

    public void MarkDeleted()
    {
        Guard.That(Status != FileAssetStatus.Deleted, "The file is already deleted.");
        Status = FileAssetStatus.Deleted;
    }
}
