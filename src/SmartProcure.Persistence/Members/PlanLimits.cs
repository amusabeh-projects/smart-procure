using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Persistence.Members;

/// <summary>Limits and modules of the tenant's current plan. A tenant without a current subscription has no limit.</summary>
public sealed class PlanLimits(PlatformDbContext platform) : IPlanLimits
{
    public Task<int?> GetAsync(Guid tenantId, string limitKey, CancellationToken ct = default) =>
        (from s in platform.Subscriptions.AsNoTracking()
         join l in platform.PlanLimits.AsNoTracking() on s.PlanId equals l.PlanId
         where s.TenantId == tenantId && s.IsCurrent && l.LimitKey == limitKey
         select (int?)l.Value).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlySet<string>> ModulesAsync(Guid tenantId, CancellationToken ct = default) =>
        (await (from s in platform.Subscriptions.AsNoTracking()
                join f in platform.PlanFeatures.AsNoTracking() on s.PlanId equals f.PlanId
                where s.TenantId == tenantId && s.IsCurrent && f.FeatureCode == null
                select f.ModuleCode).ToListAsync(ct))
        .ToHashSet(StringComparer.Ordinal);
}
