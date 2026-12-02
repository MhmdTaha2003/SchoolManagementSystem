using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Academic.Entities;

/// <summary>
/// Permanent class group belonging to one grade; not recreated each academic year.
/// Unique (GradeId, Name) is an Application/database rule.
/// </summary>
public sealed class Section : BaseEntity
{
    public Guid GradeId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    private Section() { }

    public static Section Create(Guid gradeId, string name) => new()
    {
        GradeId = Guard.NotEmpty(gradeId, nameof(gradeId)),
        Name = Guard.NotBlank(name, nameof(name), 50),
        IsActive = true
    };

    public void Rename(string name) => Name = Guard.NotBlank(name, nameof(name), 50);
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
