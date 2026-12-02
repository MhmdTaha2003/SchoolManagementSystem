using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Learning.Entities;

/// <summary>A lesson inside a <see cref="Unit"/>. Materials keep a contiguous 1..n display order.</summary>
public sealed class Lesson : BaseEntity
{
    private readonly List<LessonMaterial> _materials = [];

    public Guid UnitId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int DisplayOrder { get; private set; }
    public PublicationStatus Status { get; private set; }
    public IReadOnlyCollection<LessonMaterial> Materials => _materials.OrderBy(m => m.DisplayOrder).ToList().AsReadOnly();

    private Lesson() { }

    internal Lesson(Guid unitId, string title, string? description, int displayOrder)
    {
        UnitId = unitId;
        Title = Guard.NotBlank(title, nameof(title), 200);
        Description = Guard.Optional(description, nameof(description), 2000);
        DisplayOrder = displayOrder;
        Status = PublicationStatus.Draft;
    }

    public void Update(string title, string? description)
    {
        Title = Guard.NotBlank(title, nameof(title), 200);
        Description = Guard.Optional(description, nameof(description), 2000);
    }

    public void Publish() => Status = PublicationStatus.Published;
    public void Hide() => Status = PublicationStatus.Hidden;
    public void RevertToDraft() => Status = PublicationStatus.Draft;

    public LessonMaterial AddMaterial(Guid fileAssetId, string displayName)
    {
        Guard.That(_materials.All(m => m.FileAssetId != fileAssetId), "This file is already attached to the lesson.");
        var material = new LessonMaterial(Id, fileAssetId, displayName,
            (_materials.Count == 0 ? 0 : _materials.Max(m => m.DisplayOrder)) + 1);
        _materials.Add(material);
        return material;
    }

    public void RenameMaterial(Guid materialId, string displayName) => GetMaterial(materialId).Rename(displayName);

    public void RemoveMaterial(Guid materialId)
    {
        _materials.Remove(GetMaterial(materialId));
        Renumber(_materials.OrderBy(m => m.DisplayOrder).ToList());
    }

    /// <summary>Sets the order of all materials; <paramref name="orderedMaterialIds"/> must list every material once.</summary>
    public void ReorderMaterials(IReadOnlyList<Guid> orderedMaterialIds)
    {
        Guard.That(orderedMaterialIds.Count == _materials.Count && orderedMaterialIds.Distinct().Count() == _materials.Count
                   && _materials.All(m => orderedMaterialIds.Contains(m.Id)),
            "The new order must list every material exactly once.");
        Renumber(orderedMaterialIds.Select(GetMaterial).ToList());
    }

    internal void SetOrder(int order) => DisplayOrder = order;

    private static void Renumber(List<LessonMaterial> ordered)
    {
        for (var i = 0; i < ordered.Count; i++) ordered[i].SetOrder(i + 1);
    }

    private LessonMaterial GetMaterial(Guid id)
        => _materials.FirstOrDefault(m => m.Id == id) ?? throw new DomainException("The material was not found in this lesson.");
}
