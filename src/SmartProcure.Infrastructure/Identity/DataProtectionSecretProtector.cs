using Microsoft.AspNetCore.DataProtection;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Infrastructure.Identity;

/// <summary>
/// ASP.NET Data Protection: authenticated encryption with rotating keys. Locally the keys live in the user profile;
/// in Azure they are persisted to Blob Storage and wrapped by Key Vault (configured with the deployment).
/// </summary>
public sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private readonly IDataProtector _secrets = provider.CreateProtector("SmartProcure.Secrets.v1");

    public string Protect(string value) => _secrets.Protect(value);

    public string Unprotect(string protectedValue) => _secrets.Unprotect(protectedValue);

    public string ProtectFor(string purpose, string value, TimeSpan lifetime) =>
        provider.CreateProtector("SmartProcure.Challenges.v1", purpose).ToTimeLimitedDataProtector().Protect(value, lifetime);

    public string? UnprotectFor(string purpose, string token)
    {
        try
        {
            return provider.CreateProtector("SmartProcure.Challenges.v1", purpose).ToTimeLimitedDataProtector().Unprotect(token);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null; // forged, wrong purpose or expired: all look the same to the caller
        }
    }
}
