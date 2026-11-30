using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;

namespace SmartProcure.Infrastructure.Tenancy;

/// <summary>
/// Scoped holder for the current tenant. Set once per scope by the resolution middleware or a job
/// runner; a second, different value in the same scope is a bug and throws.
/// </summary>
public sealed class TenantContext : ITenantContext, ITenantContextSetter
{
    public Guid? TenantId { get; private set; }
    public TenantState? State { get; private set; }
    public bool IsPlatformScope { get; private set; }

    public void SetTenant(Guid tenantId, TenantState state)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }
        if (TenantId.HasValue && TenantId != tenantId)
        {
            throw new InvalidOperationException("The tenant for this scope is already set to a different value.");
        }
        TenantId = tenantId;
        State = state;
        IsPlatformScope = false;
    }

    public void SetPlatformScope()
    {
        if (TenantId.HasValue)
        {
            throw new InvalidOperationException("A tenant scope cannot be switched to platform scope.");
        }
        IsPlatformScope = true;
    }
}
