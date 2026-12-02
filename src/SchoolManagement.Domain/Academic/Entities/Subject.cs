using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Academic.Entities;

/// <summary>Subject catalogue entry. Code is normalised to upper case; uniqueness is a database constraint.</summary>
public sealed class Subject : BaseEntity
{
    public string Code { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    private Subject() { }

    public static Subject Create(string code, string nameAr, string nameEn) => new()
    {
        Code = Guard.NotBlank(code, nameof(code), 20).ToUpperInvariant(),
        NameAr = Guard.NotBlank(nameAr, nameof(nameAr), 100),
        NameEn = Guard.NotBlank(nameEn, nameof(nameEn), 100),
        IsActive = true
    };

    public void Rename(string nameAr, string nameEn)
    {
        NameAr = Guard.NotBlank(nameAr, nameof(nameAr), 100);
        NameEn = Guard.NotBlank(nameEn, nameof(nameEn), 100);
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
