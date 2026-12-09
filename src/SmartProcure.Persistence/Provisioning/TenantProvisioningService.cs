using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;
using SmartProcure.Domain.Processes;
using SmartProcure.Domain.Reference;

namespace SmartProcure.Persistence.Provisioning;

/// <summary>
/// The two parts run as different SQL principals (app_platform, then app_tenant), so they cannot share one
/// transaction: the platform rows are written first and deleted again if the tenant part fails.
/// </summary>
public sealed partial class TenantProvisioningService(PlatformDbContext platform, IServiceScopeFactory scopes, IClock clock)
    : ITenantProvisioningService
{
    private const string FallbackIndustry = "General";

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();

    public async Task<ProvisionedTenant> ProvisionAsync(ProvisionTenantRequest request, CancellationToken ct = default)
    {
        var plan = await PrepareAsync(request, ct);

        var tenant = new Tenant(request.OrganizationName, request.Slug, request.BaseCurrencyCode, request.DefaultLanguage, request.TimeZone, plan.IndustryId);
        var now = clock.UtcNow;
        var subscription = new Subscription(tenant.Id, plan.PlanId, now, now.AddDays(plan.TrialDays > 0 ? plan.TrialDays : 365));
        platform.Tenants.Add(tenant);
        platform.Subscriptions.Add(subscription);
        await platform.SaveChangesAsync(ct);

        try
        {
            return await ProvisionTenantDataAsync(tenant.Id, request, plan, ct);
        }
        catch
        {
            // Nothing of the tenant part was committed (one transaction), so only the platform rows need undoing.
            platform.ChangeTracker.Clear();
            platform.Subscriptions.Remove(subscription);
            platform.Tenants.Remove(tenant);
            await platform.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    private sealed record Plan(Guid PlanId, int TrialDays, Guid IndustryId, IReadOnlySet<string> Modules,
        TemplatePayload Template, string TemplateName, IReadOnlyList<SystemUnit> SystemUnits);

    /// <summary>Everything is checked and loaded before anything is written.</summary>
    private async Task<Plan> PrepareAsync(ProvisionTenantRequest r, CancellationToken ct)
    {
        var slug = r.Slug.Trim().ToLowerInvariant();
        if (slug.Length is < 3 or > 63 || !SlugPattern().IsMatch(slug))
        {
            throw new DomainException("tenant.slug", "Use 3–63 lowercase letters, digits and single hyphens.");
        }
        if (string.IsNullOrWhiteSpace(r.OrganizationName))
        {
            throw new DomainException("tenant.name", "The organization name is required.");
        }
        if (await platform.Tenants.AnyAsync(t => t.Slug == slug, ct))
        {
            throw new DomainException("tenant.slug-taken", "This address is already taken.");
        }
        var currency = r.BaseCurrencyCode.ToUpperInvariant();
        var country = r.CountryCode.ToUpperInvariant();
        if (!await platform.Currencies.AnyAsync(c => c.Code == currency, ct)
            || !await platform.Countries.AnyAsync(c => c.Code == country, ct)
            || !await platform.Languages.AnyAsync(l => l.Code == r.DefaultLanguage, ct))
        {
            throw new DomainException("tenant.reference", "Unknown country, currency or language.");
        }
        if (!await platform.UserAccounts.AnyAsync(u => u.Id == r.OwnerUserAccountId, ct))
        {
            throw new DomainException("tenant.owner", "The owner account does not exist.");
        }

        var industry = await platform.Industries.SingleOrDefaultAsync(i => i.Code == r.IndustryCode && i.IsActive, ct)
            ?? throw new DomainException("tenant.industry", $"Unknown industry '{r.IndustryCode}'.");
        var (template, templateName) = await LatestTemplateAsync(industry, ct);

        var subscriptionPlan = await platform.SubscriptionPlans.SingleOrDefaultAsync(p => p.Code == r.PlanCode && p.IsActive, ct)
            ?? throw new DomainException("tenant.plan", $"Unknown plan '{r.PlanCode}'.");
        var modules = (await platform.PlanFeatures.Where(f => f.PlanId == subscriptionPlan.Id).Select(f => f.ModuleCode).ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);
        var units = await platform.SystemUnits.AsNoTracking().OrderBy(u => u.Code).ToListAsync(ct);

        return new Plan(subscriptionPlan.Id, subscriptionPlan.TrialDays, industry.Id, modules, template, templateName, units);
    }

    /// <summary>The industry's newest published template, or the General one when the industry has none yet.</summary>
    private async Task<(TemplatePayload Template, string Name)> LatestTemplateAsync(Industry industry, CancellationToken ct)
    {
        foreach (var candidate in new[] { industry.Id, (await platform.Industries.SingleAsync(i => i.Code == FallbackIndustry, ct)).Id })
        {
            var template = await platform.IndustryTemplates.AsNoTracking()
                .Where(t => t.IndustryId == candidate && t.PublishedAt != null)
                .OrderByDescending(t => t.Version)
                .FirstOrDefaultAsync(ct);
            if (template is not null)
            {
                var payload = TemplatePayload.Parse(template.Payload);
                payload.Validate();
                var code = candidate == industry.Id ? industry.Code : FallbackIndustry;
                return (payload, $"{code} v{template.Version}");
            }
        }
        throw new InvalidOperationException("No published industry template exists. Has the platform catalog been seeded?");
    }

    private async Task<ProvisionedTenant> ProvisionTenantDataAsync(Guid tenantId, ProvisionTenantRequest r, Plan plan, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetTenant(tenantId, TenantState.Trial);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            db.ChangeTracker.Clear(); // a replay starts from nothing
            await using var tx = await db.Database.BeginTransactionAsync(token);
            var t = plan.Template;
            var now = clock.UtcNow;
            var today = DateOnly.FromDateTime(now);

            // Organization, settings, modules.
            db.Organizations.Add(new Organization(TranslatedText.Of(r.DefaultLanguage, r.OrganizationName.Trim()), r.CountryCode, r.BaseCurrencyCode));
            foreach (var (key, value) in t.Settings)
            {
                // The column must hold a JSON object or array (ISJSON), so plain values are stored as {"value": …}.
                var json = value.ValueKind is JsonValueKind.Object or JsonValueKind.Array ? value.GetRawText() : $$"""{"value":{{value.GetRawText()}}}""";
                db.OrganizationSettings.Add(new OrganizationSetting(key, json));
            }
            foreach (var module in PlatformCatalog.AllModules.Where(m => m.Code != PlatformCatalog.Modules.Platform))
            {
                db.TenantModules.Add(new TenantModule(module.Code, module.IsCore || plan.Modules.Contains(module.Code)));
            }

            // Main branch and store.
            var branch = new Branch("MAIN", PlatformCatalog.Name("Main branch", "الفرع الرئيسي"));
            var warehouse = new Warehouse("WH-MAIN", PlatformCatalog.Name("Main store", "المستودع الرئيسي"), branch.Id);
            db.Branches.Add(branch);
            db.Warehouses.Add(warehouse);

            // Units: system units first, then the industry's own.
            foreach (var unit in plan.SystemUnits)
            {
                db.UnitsOfMeasure.Add(new UnitOfMeasure(unit.Code, unit.Name, unit.Dimension, isSystemCopy: true));
            }
            foreach (var unit in t.Units.Where(u => plan.SystemUnits.All(s => !s.Code.Equals(u.Code, StringComparison.OrdinalIgnoreCase))))
            {
                db.UnitsOfMeasure.Add(new UnitOfMeasure(unit.Code, PlatformCatalog.Name(unit.En, unit.Ar), unit.Dimension, isSystemCopy: false));
            }
            AddCategories(db, t.Categories, null);

            // Roles and the owner membership.
            var roles = new Dictionary<string, Role>(StringComparer.OrdinalIgnoreCase);
            foreach (var spec in t.Roles)
            {
                var role = new Role(spec.Code, PlatformCatalog.Name(spec.En, spec.Ar), isSystem: true, isOwner: spec.Owner);
                foreach (var permission in spec.Permissions.SelectMany(TemplatePayload.ExpandPermission).Distinct())
                {
                    role.Grant(permission);
                }
                roles[spec.Code] = role;
                db.Roles.Add(role);
            }
            var owner = new OrganizationUser(r.OwnerUserAccountId, r.OwnerDisplayName);
            owner.Activate();
            owner.Place(branch.Id, null, null);
            db.OrganizationUsers.Add(owner);
            db.UserRoleAssignments.Add(new UserRoleAssignment(owner.Id, roles.Values.Single(x => x.IsOwner).Id, ScopeType.Organization, null));

            // Numbering.
            foreach (var s in t.Sequences)
            {
                db.DocumentSequences.Add(new DocumentSequence(s.Key, null, s.Prefix, s.Pattern, s.Reset, DocumentSequence.PeriodFor(s.Reset, today)));
            }

            // Workflows and request types as drafts.
            var workflows = new Dictionary<string, WorkflowVersion>(StringComparer.OrdinalIgnoreCase);
            foreach (var spec in t.Workflows)
            {
                var definition = new WorkflowDefinition(spec.Code, PlatformCatalog.Name(spec.En, spec.Ar), spec.AppliesTo);
                var version = new WorkflowVersion(definition.Id, 1);
                foreach (var stage in spec.Stages)
                {
                    var added = version.AddStage(PlatformCatalog.Name(stage.En, stage.Ar), stage.Mode, stage.RequiredApprovals, stage.SlaHours);
                    foreach (var approver in stage.Approvers)
                    {
                        version.AddApprover(added.StageNo, approver.Type, roleId: approver.Role is { } code ? roles[code].Id : null);
                    }
                }
                db.WorkflowDefinitions.Add(definition);
                db.WorkflowVersions.Add(version);
                workflows[spec.Code] = version;
            }
            var requestTypes = new List<(RequestType Type, RequestTypeVersion Version, WorkflowVersion Workflow)>();
            foreach (var spec in t.RequestTypes)
            {
                var type = new RequestType(spec.Code, PlatformCatalog.Name(spec.En, spec.Ar), spec.Icon);
                var workflow = workflows[spec.Workflow];
                var version = new RequestTypeVersion(type.Id, 1, spec.ToBehavior(), workflow.Id, spec.Sequence);
                db.RequestTypes.Add(type);
                db.RequestTypeVersions.Add(version);
                requestTypes.Add((type, version, workflow));
            }
            await db.SaveChangesAsync(token);

            // Publishing happens in separate saves: the immutability triggers refuse stage rows under a published version.
            foreach (var workflow in workflows.Values)
            {
                workflow.Publish(now);
            }
            await db.SaveChangesAsync(token);
            foreach (var (type, version, workflow) in requestTypes)
            {
                version.Publish(workflow, now);
                type.UseVersion(version);
            }
            await db.SaveChangesAsync(token);

            await tx.CommitAsync(token);
            return new ProvisionedTenant(tenantId, owner.Id, branch.Id, warehouse.Id, plan.TemplateName);
        }, ct);
    }

    private static void AddCategories(AppDbContext db, IReadOnlyList<TemplateCategory>? categories, ProductCategory? parent)
    {
        foreach (var spec in categories ?? [])
        {
            var category = new ProductCategory(spec.Code, PlatformCatalog.Name(spec.En, spec.Ar), parent);
            db.ProductCategories.Add(category);
            AddCategories(db, spec.Children, category);
        }
    }
}
