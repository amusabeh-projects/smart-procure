namespace SmartProcure.Domain.Identity;

/// <summary>
/// NIST 800-63B style: at least 10 characters, no composition rules, and not a known common password
/// (Phase 3 spec, section 8). Spaces are allowed, so pass phrases work.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 10;
    public const int MaxLength = 128;

    // Starter list of common passwords of 10+ characters; the full 100,000-entry list replaces it (see the PR).
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "1234567890", "0123456789", "0987654321", "1111111111", "0000000000", "1234512345", "1122334455",
        "qwertyuiop", "qwerty1234", "qwerty12345", "1q2w3e4r5t", "1qaz2wsx3edc", "zaq12wsxcde3", "asdfghjkl1",
        "password12", "password123", "password1234", "passw0rd123", "iloveyou12", "iloveyou123", "abcdefghij",
        "abc1234567", "abcd123456", "aa12345678", "a123456789", "123456789a", "1234567890a", "welcome123",
        "letmein123", "admin12345", "administrator", "changeme123", "sunshine123", "princess123", "football123",
        "baseball123", "superman123", "trustno1234", "smartprocure", "smartprocure1", "p@ssw0rd123",
    };

    /// <returns>Null when the password is acceptable, otherwise the reason.</returns>
    public static string? Problem(string? password)
    {
        if (password is null || password.Length < MinLength) return $"Use at least {MinLength} characters.";
        if (password.Length > MaxLength) return $"Use at most {MaxLength} characters.";
        if (password.Distinct().Count() < 4 || Common.Contains(password)) return "This password is too common. Choose another.";
        return null;
    }
}
