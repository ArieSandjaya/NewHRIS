namespace Ohrm.Core.Authentication;

/// <summary>
/// Password strength rules. Defaults are the values OrangeHRM 5.4+ seeds under <c>auth.password_policy.*</c>
/// (min length 8, at least one upper-case, lower-case, digit and special character, spaces not allowed).
/// </summary>
public sealed class PasswordPolicy
{
    public int MinLength { get; init; } = 8;

    public int MaxLength { get; init; } = 64;

    public int MinUppercase { get; init; } = 1;

    public int MinLowercase { get; init; } = 1;

    public int MinDigits { get; init; } = 1;

    public int MinSpecial { get; init; } = 1;

    public bool AllowSpaces { get; init; } = false;

    public IReadOnlyList<string> Validate(string password)
    {
        var errors = new List<string>();
        if (password.Length < MinLength)
        {
            errors.Add("Should have at least " + MinLength + " characters");
        }
        if (password.Length > MaxLength)
        {
            errors.Add("Should not exceed " + MaxLength + " characters");
        }
        if (!AllowSpaces && password.Contains(' '))
        {
            errors.Add("Should not contain spaces");
        }
        if (password.Count(char.IsUpper) < MinUppercase)
        {
            errors.Add("Should have at least " + MinUppercase + " upper-case letter(s)");
        }
        if (password.Count(char.IsLower) < MinLowercase)
        {
            errors.Add("Should have at least " + MinLowercase + " lower-case letter(s)");
        }
        if (password.Count(char.IsDigit) < MinDigits)
        {
            errors.Add("Should have at least " + MinDigits + " digit(s)");
        }
        if (password.Count(c => !char.IsLetterOrDigit(c) && c != ' ') < MinSpecial)
        {
            errors.Add("Should have at least " + MinSpecial + " special character(s)");
        }
        return errors;
    }
}
