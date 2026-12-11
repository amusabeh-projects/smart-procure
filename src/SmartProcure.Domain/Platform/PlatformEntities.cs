using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Platform;

/// <summary>One registered organization's environment. Platform data: no TenantId column, no RLS.</summary>
public sealed class Tenant : Entity
{
    private Tenant() { }

    public Tenant(string name, string slug, string baseCurrencyCode, string defaultLanguage, string timeZone, Guid? industryId)
    {
        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        BaseCurrencyCode = baseCurrencyCode.ToUpperInvariant();
        DefaultLanguage = defaultLanguage;
        TimeZone = timeZone;
        IndustryId = industryId;
        State = TenantState.Trial;
        DeploymentMode = DeploymentMode.Shared;
        CreatedAt = DateTime.UtcNow;
    }

    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public TenantState State { get; private set; }
    public Guid? IndustryId { get; private set; }
    public string BaseCurrencyCode { get; private set; } = null!;
    public string DefaultLanguage { get; private set; } = null!;
    public string TimeZone { get; private set; } = null!;
    public DeploymentMode DeploymentMode { get; private set; }

    /// <summary>Key Vault secret name for a dedicated database; null while Shared.</summary>
    public string? ConnectionKey { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new DomainException("tenant.name", "The organization name is required (200 characters at most).");
        }
        Name = name.Trim();
    }

    /// <summary>Onboarding step 2. The caller checks the currency against ref.Currencies and the document lock.</summary>
    public void ChangeRegion(string baseCurrencyCode, string defaultLanguage, string timeZone)
    {
        BaseCurrencyCode = baseCurrencyCode.Trim().ToUpperInvariant();
        DefaultLanguage = defaultLanguage.Trim().ToLowerInvariant();
        TimeZone = timeZone.Trim();
    }

    public void ChangeState(TenantState next)
    {
        // Lifecycle: Trial/Active -> Grace -> ReadOnly -> Suspended; reactivation allowed from any. Never deleted.
        State = next;
    }

    public void MoveToDedicated(string connectionKey)
    {
        DeploymentMode = DeploymentMode.Dedicated;
        ConnectionKey = connectionKey;
    }
}

public sealed class SubscriptionPlan : Entity
{
    private SubscriptionPlan() { }

    public SubscriptionPlan(string code, TranslatedText name, int trialDays)
    {
        Code = code;
        Name = name;
        TrialDays = trialDays;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public decimal? PriceMonthly { get; private set; }
    public int TrialDays { get; private set; }
    public bool IsActive { get; private set; }
}

public sealed class PlanLimit : Entity
{
    private PlanLimit() { }

    public PlanLimit(Guid planId, string limitKey, int value)
    {
        PlanId = planId;
        LimitKey = limitKey;
        Value = value;
    }

    public Guid PlanId { get; private set; }
    public string LimitKey { get; private set; } = null!; // Users, Branches, Warehouses, StorageMb
    public int Value { get; private set; }
}

public sealed class Subscription : Entity
{
    private Subscription() { }

    public Subscription(Guid tenantId, Guid planId, DateTime startsAt, DateTime endsAt)
    {
        TenantId = tenantId;
        PlanId = planId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        IsCurrent = true;
    }

    // Platform table: TenantId is a plain column here, not an ITenantOwned marker.
    public Guid TenantId { get; private set; }
    public Guid PlanId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime? GraceEndsAt { get; private set; }
    public DateTime? ReadOnlyEndsAt { get; private set; }
    public bool AutoRenew { get; private set; }
    public bool IsCurrent { get; private set; }

    public void Supersede() => IsCurrent = false;
}
