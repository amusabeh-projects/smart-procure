using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Platform;
using static SmartProcure.Domain.Platform.PlatformCatalog;

namespace SmartProcure.Persistence.Platform;

/// <summary>
/// Brings the platform catalog in the database up to <see cref="PlatformCatalog"/> (spec 7.3). Safe to run on every
/// deployment and on every API start: it only adds what is missing and refreshes module and industry names.
/// It never deletes, and never changes plans, limits or features that already exist (platform admins own those).
/// </summary>
public sealed class PlatformCatalogSeeder(PlatformDbContext db)
{
    public sealed record SeedResult(int Modules, int Permissions, int Plans, int Limits, int Features, int Industries)
    {
        public int Total => Modules + Permissions + Plans + Limits + Features + Industries;
    }

    public async Task<SeedResult> SeedAsync(CancellationToken ct = default)
    {
        // Modules first: permissions and plan features reference them by code.
        var modules = await db.ModuleDefinitions.ToDictionaryAsync(m => m.Code, ct);
        var addedModules = 0;
        foreach (var spec in AllModules)
        {
            if (modules.TryGetValue(spec.Code, out var existing))
            {
                existing.Update(Name(spec.English, spec.Arabic), spec.IsCore);
            }
            else
            {
                db.ModuleDefinitions.Add(new ModuleDefinition(spec.Code, Name(spec.English, spec.Arabic), spec.IsCore));
                addedModules++;
            }
        }

        var permissions = (await db.PermissionDefinitions.Select(p => p.Code).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var addedPermissions = 0;
        foreach (var code in AllPermissions.Where(c => !permissions.Contains(c)))
        {
            db.PermissionDefinitions.Add(new PermissionDefinition(code, IsPlatformPermission(code)));
            addedPermissions++;
        }

        var industries = await db.Industries.ToDictionaryAsync(i => i.Code, ct);
        var addedIndustries = 0;
        foreach (var spec in AllIndustries)
        {
            if (industries.TryGetValue(spec.Code, out var existing))
            {
                existing.Rename(Name(spec.English, spec.Arabic));
            }
            else
            {
                db.Industries.Add(new Industry(spec.Code, Name(spec.English, spec.Arabic)));
                addedIndustries++;
            }
        }

        var plans = await db.SubscriptionPlans.Select(p => p.Code).ToListAsync(ct);
        int addedPlans = 0, addedLimits = 0, addedFeatures = 0;
        foreach (var spec in AllPlans.Where(p => !plans.Contains(p.Code)))
        {
            var plan = new SubscriptionPlan(spec.Code, Name(spec.English, spec.Arabic), spec.TrialDays);
            db.SubscriptionPlans.Add(plan);
            addedPlans++;
            foreach (var (key, value) in spec.Limits)
            {
                db.PlanLimits.Add(new PlanLimit(plan.Id, key, value));
                addedLimits++;
            }
            foreach (var module in spec.ModuleCodes)
            {
                db.PlanFeatures.Add(new PlanFeature(plan.Id, module));
                addedFeatures++;
            }
        }

        await db.SaveChangesAsync(ct);
        return new SeedResult(addedModules, addedPermissions, addedPlans, addedLimits, addedFeatures, addedIndustries);
    }
}
