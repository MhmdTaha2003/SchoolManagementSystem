using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Academic.Entities;

/// <summary>A school grade (1–10). Reference data; unique Number is a database constraint.</summary>
public sealed class Grade : BaseEntity
{
    public const int MinNumber = 1;
    public const int MaxNumber = 10;

    public int Number { get; private set; }
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;

    private Grade() { }

    public static Grade Create(int number, string nameAr, string nameEn)
    {
        Guard.That(number is >= MinNumber and <= MaxNumber, $"Grade number must be between {MinNumber} and {MaxNumber}.");
        return new Grade
        {
            Number = number,
            NameAr = Guard.NotBlank(nameAr, nameof(nameAr), 100),
            NameEn = Guard.NotBlank(nameEn, nameof(nameEn), 100)
        };
    }

    public void Rename(string nameAr, string nameEn)
    {
        NameAr = Guard.NotBlank(nameAr, nameof(nameAr), 100);
        NameEn = Guard.NotBlank(nameEn, nameof(nameEn), 100);
    }
}
