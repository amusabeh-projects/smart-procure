using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Platform;

namespace SmartProcure.Persistence.Identity;

/// <summary>Phase 3 spec, section 3. Platform code (app_platform); the organization itself comes from ITenantProvisioningService.</summary>
public sealed class RegistrationService(PlatformDbContext db, IPasswordHasher hasher, ITenantProvisioningService provisioning,
    ICaptchaVerifier captcha, IClock clock) : IRegistrationService
{
    public static readonly TimeSpan ConfirmWithin = TimeSpan.FromDays(7);

    // Arabic-speaking countries start in Arabic (approved default for the Gulf); everyone can change it later.
    private static readonly HashSet<string> ArabicCountries = ["SA", "AE", "KW", "BH", "QA", "OM", "EG", "JO"];

    private static readonly Dictionary<string, string> CountryTimeZones = new()
    {
        ["SA"] = "Asia/Riyadh", ["AE"] = "Asia/Dubai", ["KW"] = "Asia/Kuwait", ["BH"] = "Asia/Bahrain", ["QA"] = "Asia/Qatar",
        ["OM"] = "Asia/Muscat", ["EG"] = "Africa/Cairo", ["JO"] = "Asia/Amman", ["US"] = "America/New_York", ["GB"] = "Europe/London",
        ["DE"] = "Europe/Berlin", ["FR"] = "Europe/Paris", ["CN"] = "Asia/Shanghai", ["IN"] = "Asia/Kolkata", ["PK"] = "Asia/Karachi",
        ["TR"] = "Europe/Istanbul",
    };

    public async Task RegisterAsync(RegistrationRequest r, CancellationToken ct = default)
    {
        // 1. Everything that can be checked without revealing whether the email is known.
        if (string.IsNullOrWhiteSpace(r.Name) || string.IsNullOrWhiteSpace(r.OrganizationName))
        {
            throw new DomainException("register.name", "Your name and the organization name are required.");
        }
        if (string.IsNullOrWhiteSpace(r.Email) || !r.Email.Contains('@', StringComparison.Ordinal) || r.Email.Length > 256)
        {
            throw new DomainException("register.email", "Enter a valid email address.");
        }
        if (PasswordPolicy.Problem(r.Password) is { } weak)
        {
            throw new DomainException("auth.weak_password", weak);
        }
        var slugCheck = await CheckSlugAsync(r.Slug, ct);
        if (!slugCheck.Available)
        {
            throw new DomainException("tenant.slug-taken", slugCheck.Reason!);
        }
        var country = (r.CountryCode ?? "").Trim().ToUpperInvariant();
        var currency = await db.Countries.Where(c => c.Code == country).Select(c => c.DefaultCurrencyCode).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("register.country", "Choose a country from the list.");
        if (!await captcha.VerifyAsync(r.CaptchaToken, r.IpAddress, ct))
        {
            throw new DomainException("register.captcha", "Please complete the check that you are not a robot.");
        }

        // 2. A known email: same answer to the caller, a notice to the owner of the address, nothing created.
        var now = clock.UtcNow;
        var normalized = UserAccount.Normalize(r.Email);
        var existing = await db.UserAccounts.Where(a => a.NormalizedEmail == normalized).Select(a => (Guid?)a.Id).SingleOrDefaultAsync(ct);
        if (existing is { } existingId)
        {
            await PlatformOutbox.EnqueueAsync(db, AccountEmailMessages.AccountExistsNotice, new { userAccountId = existingId }, now, ct);
            return;
        }

        // 3. The account, then the organization; if the organization fails, the account goes too.
        var language = ArabicCountries.Contains(country) ? "ar" : "en";
        var account = new UserAccount(r.Email, hasher.Hash(r.Password), language);
        db.UserAccounts.Add(account);
        await db.SaveChangesAsync(ct);
        try
        {
            await provisioning.ProvisionAsync(new ProvisionTenantRequest(
                r.OrganizationName.Trim(), r.Slug, r.IndustryCode, country, currency, language, TimeZoneFor(r.TimeZone, country),
                account.Id, r.Name.Trim()), ct);
        }
        catch
        {
            db.ChangeTracker.Clear();
            await db.UserAccounts.Where(a => a.Id == account.Id).ExecuteDeleteAsync(CancellationToken.None);
            throw;
        }

        // 4. The confirmation email; until it is used, sign-in stops at "confirm your email first".
        await PlatformOutbox.EnqueueAsync(db, AccountEmailMessages.EmailConfirmationRequested, new { userAccountId = account.Id }, now, ct);
    }

    public async Task<SlugCheck> CheckSlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = TenantSlug.Normalize(slug);
        if (TenantSlug.Problem(normalized) is { } problem)
        {
            return new SlugCheck(false, problem);
        }
        return await db.Tenants.AnyAsync(t => t.Slug == normalized, ct)
            ? new SlugCheck(false, "This address is already taken.")
            : new SlugCheck(true, null);
    }

    public async Task<int> SuspendUnconfirmedAsync(CancellationToken ct = default)
    {
        var cutoff = clock.UtcNow - ConfirmWithin;
        const byte trial = (byte)TenantState.Trial;
        // Trial organizations older than 7 days in which no member has ever confirmed an email.
        var ids = await db.Database.SqlQuery<Guid>($"""
            SELECT t.[Id] AS [Value]
            FROM [platform].[Tenants] t
            WHERE t.[State] = {trial} AND t.[CreatedAt] < {cutoff}
              AND NOT EXISTS (
                SELECT 1 FROM [org].[OrganizationUsers] m
                JOIN [identity].[UserAccounts] a ON a.[Id] = m.[UserAccountId]
                WHERE m.[TenantId] = t.[Id] AND a.[EmailConfirmed] = 1)
            """).ToListAsync(ct);
        if (ids.Count == 0) return 0;

        var tenants = await db.Tenants.Where(t => ids.Contains(t.Id)).ToListAsync(ct);
        foreach (var tenant in tenants)
        {
            tenant.ChangeState(TenantState.Suspended); // kept, not deleted: audit rows are append-only
        }
        await db.SaveChangesAsync(ct);
        return tenants.Count;
    }

    private static string TimeZoneFor(string? requested, string country)
    {
        if (!string.IsNullOrWhiteSpace(requested) && TimeZoneInfo.TryFindSystemTimeZoneById(requested.Trim(), out _))
        {
            return requested.Trim();
        }
        return CountryTimeZones.GetValueOrDefault(country, "UTC");
    }
}
