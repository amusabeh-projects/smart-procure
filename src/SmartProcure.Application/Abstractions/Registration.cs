namespace SmartProcure.Application.Abstractions;

/// <param name="TimeZone">Optional IANA zone from the browser; otherwise the country's main zone.</param>
/// <param name="CaptchaToken">Cloudflare Turnstile token from the form.</param>
public sealed record RegistrationRequest(
    string Name,
    string Email,
    string Password,
    string OrganizationName,
    string Slug,
    string IndustryCode,
    string CountryCode,
    string? TimeZone,
    string? CaptchaToken,
    string? IpAddress);

public sealed record SlugCheck(bool Available, string? Reason);

/// <summary>
/// Self-registration (Phase 3 spec, section 3): account + trial organization in one request, usable after the
/// email is confirmed. An email that already has an account gets the same answer, and a notice by email instead.
/// </summary>
public interface IRegistrationService
{
    /// <exception cref="Domain.Common.DomainException">Invalid input: weak password, bad or taken slug, unknown industry or country, failed CAPTCHA.</exception>
    Task RegisterAsync(RegistrationRequest request, CancellationToken ct = default);

    Task<SlugCheck> CheckSlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Suspends trial organizations whose people never confirmed an email within 7 days. Returns how many.</summary>
    Task<int> SuspendUnconfirmedAsync(CancellationToken ct = default);
}

public interface ICaptchaVerifier
{
    Task<bool> VerifyAsync(string? token, string? ipAddress, CancellationToken ct = default);
}
