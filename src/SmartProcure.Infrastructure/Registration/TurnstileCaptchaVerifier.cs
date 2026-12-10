using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Infrastructure.Registration;

/// <summary>
/// Cloudflare Turnstile (approved Phase 3 decision). Off unless Captcha:SecretKey is set, so local development and
/// tests need no network; production must set it.
/// </summary>
public sealed class TurnstileCaptchaVerifier(HttpClient http, IConfiguration configuration, ILogger<TurnstileCaptchaVerifier> logger) : ICaptchaVerifier
{
    private const string VerifyUrl = "https://challenges.cloudflare.com/turnstile/v0/siteverify";

    public async Task<bool> VerifyAsync(string? token, string? ipAddress, CancellationToken ct = default)
    {
        var secret = configuration["Captcha:SecretKey"];
        if (string.IsNullOrEmpty(secret))
        {
            return true; // not configured: development and tests
        }
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var form = new Dictionary<string, string> { ["secret"] = secret, ["response"] = token };
        if (!string.IsNullOrEmpty(ipAddress)) form["remoteip"] = ipAddress;
        try
        {
            using var response = await http.PostAsync(VerifyUrl, new FormUrlEncodedContent(form), ct);
            var result = await response.Content.ReadFromJsonAsync<TurnstileResult>(ct);
            return result?.Success == true;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Turnstile could not be reached; the sign-up is refused.");
            return false;
        }
    }

    private sealed record TurnstileResult([property: JsonPropertyName("success")] bool Success);
}
