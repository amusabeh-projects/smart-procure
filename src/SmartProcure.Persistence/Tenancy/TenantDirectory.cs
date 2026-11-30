using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Persistence.Tenancy;

/// <summary>Tenant lookup for request resolution, cached for 60 seconds per tenant.</summary>
public sealed class TenantDirectory(PlatformDbContext platform, IMemoryCache cache) : ITenantDirectory
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    public async Task<TenantInfo?> GetAsync(Guid tenantId, CancellationToken ct)
    {
        if (cache.TryGetValue(Key(tenantId), out TenantInfo? cached))
        {
            return cached;
        }

        var info = await platform.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new TenantInfo(t.Id, t.Slug, t.State, t.DeploymentMode, t.ConnectionKey))
            .SingleOrDefaultAsync(ct);

        cache.Set(Key(tenantId), info, Ttl); // cache misses too, so unknown ids cannot hammer the database
        return info;
    }

    public void Invalidate(Guid tenantId) => cache.Remove(Key(tenantId));

    private static string Key(Guid tenantId) => $"tenant:{tenantId:N}";
}
