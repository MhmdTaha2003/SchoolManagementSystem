using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Teachers.Entities;

/// <summary>
/// A teacher. UserId links to the Identity user (Guid). Unique EmployeeNumber and UserId are database constraints.
/// </summary>
public sealed class Teacher : BaseEntity
{
    public Guid? UserId { get; private set; }
    public string EmployeeNumber { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public DateOnly HireDate { get; private set; }
    public bool IsActive { get; private set; }

    public string FullName => $"{FirstName} {LastName}";

    private Teacher() { }

    public static Teacher Create(string employeeNumber, string firstName, string lastName, string email,
        DateOnly hireDate, string? phoneNumber = null)
    {
        var teacher = new Teacher
        {
            EmployeeNumber = Guard.NotBlank(employeeNumber, nameof(employeeNumber), 30),
            IsActive = true
        };
        teacher.UpdateProfile(firstName, lastName, email, hireDate, phoneNumber);
        return teacher;
    }

    public void UpdateProfile(string firstName, string lastName, string email, DateOnly hireDate, string? phoneNumber)
    {
        FirstName = Guard.NotBlank(firstName, nameof(firstName), 100);
        LastName = Guard.NotBlank(lastName, nameof(lastName), 100);
        Email = Guard.Email(email, nameof(email));
        HireDate = Guard.NotDefault(hireDate, nameof(hireDate));
        PhoneNumber = Guard.Optional(phoneNumber, nameof(phoneNumber), 30);
    }

    public void LinkUser(Guid userId)
    {
        Guard.That(UserId is null, "The teacher is already linked to a user account.");
        UserId = Guard.NotEmpty(userId, nameof(userId));
    }

    public void UnlinkUser() => UserId = null;
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
