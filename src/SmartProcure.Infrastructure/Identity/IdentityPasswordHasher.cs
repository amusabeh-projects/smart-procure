using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Infrastructure.Identity;

/// <summary>ASP.NET Core Identity's PBKDF2 hasher (HMAC-SHA512), at the 210,000 iterations OWASP recommends.</summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly object User = new();

    private readonly PasswordHasher<object> _inner = new(Options.Create(new PasswordHasherOptions
    {
        CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
        IterationCount = 210_000,
    }));

    public string Hash(string password) => _inner.HashPassword(User, password);

    public PasswordCheck Verify(string hash, string password) => _inner.VerifyHashedPassword(User, hash, password) switch
    {
        PasswordVerificationResult.Success => PasswordCheck.Succeeded,
        PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SucceededRehashNeeded,
        _ => PasswordCheck.Failed,
    };
}
