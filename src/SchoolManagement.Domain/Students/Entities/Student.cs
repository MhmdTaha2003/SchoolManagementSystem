using SchoolManagement.Domain.Common;
using SchoolManagement.Domain.Students.Enums;

namespace SchoolManagement.Domain.Students.Entities;

/// <summary>
/// A student. Grade/section placement is intentionally NOT stored here; it is derived from the
/// student's <see cref="StudentEnrollment"/> for an academic year.
/// UserId links to the Identity user (Guid, per the approved Identity decision). Unique StudentNumber and
/// unique UserId are database constraints.
/// </summary>
public sealed class Student : BaseEntity
{
    public string StudentNumber { get; private set; } = string.Empty;
    public Guid? UserId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public DateOnly DateOfBirth { get; private set; }
    public Gender Gender { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Address { get; private set; }
    public bool IsActive { get; private set; }

    public string FullName => $"{FirstName} {LastName}";

    private Student() { }

    public static Student Create(string studentNumber, string firstName, string lastName, DateOnly dateOfBirth,
        Gender gender, string? email = null, string? phoneNumber = null, string? address = null)
    {
        var student = new Student
        {
            StudentNumber = Guard.NotBlank(studentNumber, nameof(studentNumber), 30),
            IsActive = true
        };
        student.UpdateProfile(firstName, lastName, dateOfBirth, gender, email, phoneNumber, address);
        return student;
    }

    public void UpdateProfile(string firstName, string lastName, DateOnly dateOfBirth, Gender gender,
        string? email, string? phoneNumber, string? address)
    {
        FirstName = Guard.NotBlank(firstName, nameof(firstName), 100);
        LastName = Guard.NotBlank(lastName, nameof(lastName), 100);
        DateOfBirth = Guard.NotDefault(dateOfBirth, nameof(dateOfBirth));
        Gender = Guard.DefinedEnum(gender, nameof(gender));
        Email = Guard.OptionalEmail(email, nameof(email));
        PhoneNumber = Guard.Optional(phoneNumber, nameof(phoneNumber), 30);
        Address = Guard.Optional(address, nameof(address), 500);
    }

    public void LinkUser(Guid userId)
    {
        Guard.That(UserId is null, "The student is already linked to a user account.");
        UserId = Guard.NotEmpty(userId, nameof(userId));
    }

    public void UnlinkUser() => UserId = null;
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
