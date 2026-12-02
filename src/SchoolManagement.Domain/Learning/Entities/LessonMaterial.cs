using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Learning.Entities;

/// <summary>A file attached to a lesson. Managed through <see cref="Lesson"/>.</summary>
public sealed class LessonMaterial : BaseEntity
{
    public Guid LessonId { get; private set; }
    public Guid FileAssetId { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }

    private LessonMaterial() { }

    internal LessonMaterial(Guid lessonId, Guid fileAssetId, string displayName, int displayOrder)
    {
        LessonId = lessonId;
        FileAssetId = Guard.NotEmpty(fileAssetId, nameof(fileAssetId));
        DisplayName = Guard.NotBlank(displayName, nameof(displayName), 200);
        DisplayOrder = displayOrder;
    }

    internal void Rename(string displayName) => DisplayName = Guard.NotBlank(displayName, nameof(displayName), 200);
    internal void SetOrder(int order) => DisplayOrder = order;
}
