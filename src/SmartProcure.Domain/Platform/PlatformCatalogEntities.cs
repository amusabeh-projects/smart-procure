using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Platform;

// Platform catalog (Phase 2 spec 4.1). Modules, permissions, plans and industries are generated from
// PlatformCatalog constants on every deployment; new entries are added, existing ones are never removed.

/// <summary>A product module that a tenant can switch on (Procurement, Inventory…). Core modules are always on.</summary>
public sealed class ModuleDefinition : Entity
{
    private ModuleDefinition() { }

    public ModuleDefinition(string code, TranslatedText name, bool isCore)
    {
        Code = code;
        Name = name;
        IsCore = isCore;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public bool IsCore { get; private set; }

    public void Update(TranslatedText name, bool isCore)
    {
        Name = name;
        IsCore = isCore;
    }
}

/// <summary>One grantable permission, coded Module.Resource.Action (e.g. Procurement.Request.Approve).</summary>
public sealed class PermissionDefinition : Entity
{
    private PermissionDefinition() { }

    public PermissionDefinition(string code, bool isPlatform)
    {
        var parts = code.Split('.');
        if (parts.Length != 3 || parts.Any(string.IsNullOrWhiteSpace))
        {
            throw new DomainException("permission.code", $"'{code}' is not Module.Resource.Action.");
        }
        Code = code;
        ModuleCode = parts[0];
        IsPlatform = isPlatform;
    }

    public string Code { get; private set; } = null!;
    public string ModuleCode { get; private set; } = null!;

    /// <summary>Platform-admin permissions are never offered to tenant roles.</summary>
    public bool IsPlatform { get; private set; }
}

/// <summary>A module (optionally one feature of it) included in a plan.</summary>
public sealed class PlanFeature : Entity
{
    private PlanFeature() { }

    public PlanFeature(Guid planId, string moduleCode, string? featureCode = null)
    {
        PlanId = planId;
        ModuleCode = moduleCode;
        FeatureCode = string.IsNullOrWhiteSpace(featureCode) ? null : featureCode.Trim();
    }

    public Guid PlanId { get; private set; }
    public string ModuleCode { get; private set; } = null!;
    public string? FeatureCode { get; private set; }
}

public sealed class Industry : Entity
{
    private Industry() { }

    public Industry(string code, TranslatedText name)
    {
        Code = code;
        Name = name;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public void Rename(TranslatedText name) => Name = name;
}

/// <summary>
/// Versioned starter data for an industry (categories, units, request types, workflows) as JSON. A draft can be
/// edited; once published it is frozen, and changes go into a new version. Tenants keep the version they started from.
/// </summary>
public sealed class IndustryTemplate : Entity
{
    private IndustryTemplate() { }

    public IndustryTemplate(Guid industryId, int version, string payloadJson)
    {
        if (version < 1)
        {
            throw new DomainException("industry-template.version", "Versions start at 1.");
        }
        IndustryId = industryId;
        Version = version;
        SetPayload(payloadJson);
    }

    public Guid IndustryId { get; private set; }
    public int Version { get; private set; }
    public string Payload { get; private set; } = null!;
    public DateTime? PublishedAt { get; private set; }

    public bool IsPublished => PublishedAt is not null;

    public void Edit(string payloadJson)
    {
        if (IsPublished)
        {
            throw new DomainException("industry-template.published", "A published template is frozen; create a new version.");
        }
        SetPayload(payloadJson);
    }

    public void Publish(DateTime at)
    {
        if (IsPublished)
        {
            throw new DomainException("industry-template.published", "This version is already published.");
        }
        PublishedAt = at;
    }

    private void SetPayload(string payloadJson) =>
        Payload = string.IsNullOrWhiteSpace(payloadJson)
            ? throw new DomainException("industry-template.payload", "The template content is required.")
            : payloadJson;
}

public enum PlatformRole : byte
{
    SuperAdmin = 1,
    Support = 2,
    Billing = 3,
}

/// <summary>A SmartProcure staff member: a UserAccount with platform-admin rights. Separate from tenant memberships.</summary>
public sealed class PlatformUser : Entity
{
    private PlatformUser() { }

    public PlatformUser(Guid userAccountId, PlatformRole role)
    {
        UserAccountId = userAccountId;
        Role = role;
        IsActive = true;
    }

    public Guid UserAccountId { get; private set; }
    public PlatformRole Role { get; private set; }
    public bool IsActive { get; private set; }

    public void ChangeRole(PlatformRole role) => Role = role;
    public void Deactivate() => IsActive = false;
}
