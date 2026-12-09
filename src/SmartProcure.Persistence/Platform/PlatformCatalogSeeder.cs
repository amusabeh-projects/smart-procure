using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Platform;
using SmartProcure.Persistence.Provisioning;
using static SmartProcure.Domain.Platform.PlatformCatalog;

namespace SmartProcure.Persistence.Platform;

/// <summary>
/// Brings the platform catalog in the database up to <see cref="PlatformCatalog"/> (spec 7.3). Safe to run on every
/// deployment and on every API start: it only adds what is missing and refreshes module and industry names.
/// It never deletes, and never changes plans, limits or features that already exist (platform admins own those).
/// </summary>
public sealed class PlatformCatalogSeeder(PlatformDbContext db)
{
    public sealed record SeedResult(int Modules, int Permissions, int Plans, int Limits, int Features, int Industries, int Templates)
    {
        public int Total => Modules + Permissions + Plans + Limits + Features + Industries + Templates;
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

        await db.SaveChangesAsync(ct); // industries must exist before their templates

        var addedTemplates = await PublishTemplatesAsync(ct);
        return new SeedResult(addedModules, addedPermissions, addedPlans, addedLimits, addedFeatures, addedIndustries, addedTemplates);
    }

    /// <summary>Embedded templates/&lt;Industry&gt;.v&lt;Version&gt;.json files, published once each; a published version is never changed.</summary>
    private async Task<int> PublishTemplatesAsync(CancellationToken ct)
    {
        var industries = await db.Industries.ToDictionaryAsync(i => i.Code, i => i.Id, StringComparer.OrdinalIgnoreCase, ct);
        var existing = (await db.IndustryTemplates.Select(t => new { t.IndustryId, t.Version }).ToListAsync(ct))
            .Select(t => (t.IndustryId, t.Version)).ToHashSet();
        var added = 0;
        foreach (var (industryCode, version, json) in EmbeddedTemplates())
        {
            if (!industries.TryGetValue(industryCode, out var industryId))
            {
                throw new InvalidOperationException($"Template for unknown industry '{industryCode}'.");
            }
            if (existing.Contains((industryId, version)))
            {
                continue;
            }
            TemplatePayload.Parse(json).Validate(); // a broken template fails the deployment, not a customer's sign-up
            var template = new IndustryTemplate(industryId, version, json);
            template.Publish(DateTime.UtcNow);
            db.IndustryTemplates.Add(template);
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    internal static IEnumerable<(string Industry, int Version, string Json)> EmbeddedTemplates()
    {
        var assembly = typeof(PlatformCatalogSeeder).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("templates/", StringComparison.Ordinal)).Order())
        {
            // templates/Restaurant.v1.json
            var file = name["templates/".Length..^".json".Length];
            var dot = file.LastIndexOf(".v", StringComparison.Ordinal);
            var version = int.Parse(file[(dot + 2)..], System.Globalization.CultureInfo.InvariantCulture);
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            yield return (file[..dot], version, reader.ReadToEnd());
        }
    }
}
