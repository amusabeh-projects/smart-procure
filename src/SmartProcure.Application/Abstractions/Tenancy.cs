using SmartProcure.Domain.Common;

namespace SmartProcure.Application.Abstractions;

/// <summary>
/// The tenant for the current request or job. Resolved only from the signed token (HTTP) or the
/// job message (background work) — never from route, header or body data.
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    TenantState? State { get; }
    bool IsPlatformScope { get; }

    Guid RequiredTenantId => TenantId ?? throw new TenantNotResolvedException();
}

/// <summary>Writable side of the tenant context; only middleware and job runners use it.</summary>
public interface ITenantContextSetter
{
    void SetTenant(Guid tenantId, TenantState state);
    void SetPlatformScope();
}

public sealed record TenantInfo(Guid Id, string Slug, TenantState State, DeploymentMode DeploymentMode, string? ConnectionKey);

/// <summary>Cached lookup of tenant state for resolution. Backed by the platform database.</summary>
public interface ITenantDirectory
{
    Task<TenantInfo?> GetAsync(Guid tenantId, CancellationToken ct);
    void Invalidate(Guid tenantId);
}

/// <summary>Returns where a tenant's data lives: the shared database today, a dedicated one later.</summary>
public interface ITenantConnectionResolver
{
    string GetConnectionString(Guid? tenantId);
}

public interface ICurrentUser
{
    Guid? UserAccountId { get; }
    Guid? MembershipId { get; }
    bool IsAuthenticated { get; }
}

public interface IClock
{
    DateTime UtcNow { get; }
}
