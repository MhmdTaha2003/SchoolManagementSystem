namespace SchoolManagement.Domain.Common;

/// <summary>Small argument/invariant helpers used by entities. Always throws <see cref="DomainException"/>.</summary>
internal static class Guard
{
    public static void That(bool condition, string message)
    {
        if (!condition) throw new DomainException(message);
    }

    /// <summary>Required, non-blank text. Returns the trimmed value.</summary>
    public static string NotBlank(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new DomainException($"{name} is required.");
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength) throw new DomainException($"{name} must not exceed {maxLength} characters.");
        return trimmed;
    }

    /// <summary>Optional text: blank becomes null.</summary>
    public static string? Optional(string? value, string name, int maxLength)
        => string.IsNullOrWhiteSpace(value) ? null : NotBlank(value, name, maxLength);

    /// <summary>Non-null text that may be empty (for body-like fields). Returns the trimmed value.</summary>
    public static string Text(string? value, string name, int maxLength)
    {
        var trimmed = (value ?? throw new DomainException($"{name} is required.")).Trim();
        if (trimmed.Length > maxLength) throw new DomainException($"{name} must not exceed {maxLength} characters.");
        return trimmed;
    }

    public static Guid NotEmpty(Guid id, string name)
    {
        if (id == Guid.Empty) throw new DomainException($"{name} is required.");
        return id;
    }

    public static DateOnly NotDefault(DateOnly date, string name)
    {
        if (date == default) throw new DomainException($"{name} is required.");
        return date;
    }

    /// <summary>Basic structural e-mail check (single '@', no spaces). Not an RFC validator.</summary>
    public static string Email(string? value, string name)
    {
        var email = NotBlank(value, name, 256);
        var at = email.IndexOf('@');
        var valid = at > 0 && at == email.LastIndexOf('@') && at < email.Length - 1
                    && !email.Any(char.IsWhiteSpace) && email.IndexOf('.', at) > at + 1 && !email.EndsWith('.');
        if (!valid) throw new DomainException($"{name} is not a valid e-mail address.");
        return email;
    }

    public static string? OptionalEmail(string? value, string name)
        => string.IsNullOrWhiteSpace(value) ? null : Email(value, name);

    public static T DefinedEnum<T>(T value, string name) where T : struct, Enum
    {
        if (!Enum.IsDefined(value)) throw new DomainException($"{name} has an invalid value.");
        return value;
    }
}
