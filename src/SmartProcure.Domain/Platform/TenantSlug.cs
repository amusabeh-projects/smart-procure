using System.Text.RegularExpressions;

namespace SmartProcure.Domain.Platform;

/// <summary>
/// The organization's address (acme in acme.smartprocure.app): 3–63 lowercase letters, digits and single hyphens,
/// not a reserved word. Only ever a hint for the sign-in screen, never trusted for data access (Phase 1).
/// </summary>
public static partial class TenantSlug
{
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "www", "api", "app", "admin", "administrator", "platform", "support", "help", "status", "docs", "mail", "email",
        "smtp", "ftp", "login", "signin", "sign-in", "signup", "sign-up", "register", "account", "accounts", "auth",
        "billing", "dashboard", "static", "assets", "cdn", "dev", "test", "staging", "demo", "smartprocure", "root", "system",
    };

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public static string Normalize(string? slug) => (slug ?? "").Trim().ToLowerInvariant();

    /// <returns>Null when the (normalized) slug can be used, otherwise the reason.</returns>
    public static string? Problem(string slug)
    {
        if (slug.Length is < 3 or > 63 || !Pattern().IsMatch(slug))
        {
            return "Use 3–63 lowercase letters, digits and single hyphens.";
        }
        return Reserved.Contains(slug) ? "This address is reserved." : null;
    }
}
