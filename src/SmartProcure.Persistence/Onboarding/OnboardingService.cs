using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;

namespace SmartProcure.Persistence.Onboarding;

/// <summary>
/// The setup wizard (Phase 3 spec section 4). It edits what the industry template created; progress is the
/// onboarding.completedSteps organization setting, so the wizard resumes on any device.
/// </summary>
public sealed partial class OnboardingService(AppDbContext app, PlatformDbContext platform, ITenantContext tenant, ITenantDirectory directory,
    IMemberAccessStore accessStore, IPlanLimits limits) : IOnboardingService
{
    public const string CompletedStepsKey = "onboarding.completedSteps";
    public const string FiscalYearStartKey = "org.fiscalYearStartMonth";
    private static readonly string[] Languages = ["en", "ar"];

    private Guid TenantId => tenant.RequiredTenantId;

    public async Task<OnboardingState> GetAsync(CancellationToken ct = default)
    {
        var platformTenant = await platform.Tenants.AsNoTracking().SingleAsync(t => t.Id == TenantId, ct);
        var organization = await app.Organizations.AsNoTracking().FirstOrDefaultAsync(ct);
        var profile = organization is null
            ? new OnboardingProfile(platformTenant.Name, null, null, null)
            : new OnboardingProfile(organization.Name.Get("en"), organization.Name.Values.GetValueOrDefault("ar"), organization.LegalName, organization.TaxNumber);

        var region = new RegionState(platformTenant.BaseCurrencyCode, await CurrencyLockedAsync(ct), platformTenant.DefaultLanguage,
            platformTenant.TimeZone, await FiscalYearStartAsync(ct));

        var branches = await app.Branches.AsNoTracking().OrderBy(b => b.Code).ToListAsync(ct);
        var stores = (await app.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync(ct)).ToLookup(w => w.BranchId);
        var places = branches.Select(b => new BranchState(b.Id, b.Code, b.Name.Get("en"), b.Name.Values.GetValueOrDefault("ar"),
                stores[b.Id].Select(w => new StoreState(w.Id, w.Code, w.Name.Get("en"), w.Name.Values.GetValueOrDefault("ar"))).ToList()))
            .ToList();

        var inPlan = await limits.ModulesAsync(TenantId, ct);
        var switchedOn = (await app.TenantModules.AsNoTracking().Where(m => m.IsEnabled).Select(m => m.ModuleCode).ToListAsync(ct)).ToHashSet();
        var modules = TenantModules()
            .Select(m => new ModuleState(m.Code, m.IsCore, m.IsCore || inPlan.Contains(m.Code),
                m.IsCore || (switchedOn.Contains(m.Code) && inPlan.Contains(m.Code))))
            .ToList();

        var users = await app.OrganizationUsers.CountAsync(m => m.Status == MemberStatus.Invited || m.Status == MemberStatus.Active, ct);
        var limitUse = new Dictionary<string, LimitUse>
        {
            [PlatformCatalog.Limits.Users] = new(users, await limits.GetAsync(TenantId, PlatformCatalog.Limits.Users, ct)),
            [PlatformCatalog.Limits.Branches] = new(branches.Count, await limits.GetAsync(TenantId, PlatformCatalog.Limits.Branches, ct)),
            [PlatformCatalog.Limits.Warehouses] = new(stores.Sum(g => g.Count()), await limits.GetAsync(TenantId, PlatformCatalog.Limits.Warehouses, ct)),
        };

        return new OnboardingState(await CompletedStepsAsync(ct), profile, region, places, modules, limitUse);
    }

    // Step 1: name (English and Arabic), legal name, VAT number. The logo comes with attachments (Phase 4).
    public async Task SaveProfileAsync(OnboardingProfile profile, CancellationToken ct = default)
    {
        var names = Names(profile.NameEn, profile.NameAr, "onboarding.name", 200);
        if (profile.LegalName?.Trim().Length > 300) throw new DomainException("onboarding.legal_name", "The legal name is too long (300 characters at most).");
        if (profile.TaxNumber?.Trim().Length > 50) throw new DomainException("onboarding.tax_number", "The VAT number is too long (50 characters at most).");

        var organization = await app.Organizations.FirstOrDefaultAsync(ct)
            ?? throw new DomainException("onboarding.no_organization", "This organization has no profile to edit.");
        organization.UpdateProfile(names, Blank(profile.LegalName), Blank(profile.TaxNumber));

        // The platform name shows in emails and the organization switcher: use the organization's own language.
        var platformTenant = await platform.Tenants.SingleAsync(t => t.Id == TenantId, ct);
        platformTenant.Rename(platformTenant.DefaultLanguage == "ar" && !string.IsNullOrWhiteSpace(profile.NameAr) ? profile.NameAr : profile.NameEn);
        await platform.SaveChangesAsync(ct);

        await MarkAsync(1, ct);
        await app.SaveChangesAsync(ct);
    }

    // Step 2: currency (locked once the first document exists), language, time zone, fiscal year start.
    public async Task SaveRegionAsync(OnboardingRegion region, CancellationToken ct = default)
    {
        var currency = (region.BaseCurrency ?? "").Trim().ToUpperInvariant();
        var language = (region.Language ?? "").Trim().ToLowerInvariant();
        if (!await platform.Currencies.AnyAsync(c => c.Code == currency, ct)) throw new DomainException("onboarding.currency", "Choose a currency from the list.");
        if (!Languages.Contains(language)) throw new DomainException("onboarding.language", "The language must be en or ar.");
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(region.TimeZone ?? "", out _)) throw new DomainException("onboarding.time_zone", "Choose a time zone from the list.");
        if (region.FiscalYearStartMonth is < 1 or > 12) throw new DomainException("onboarding.fiscal_year", "The fiscal year starts in a month from 1 to 12.");

        var platformTenant = await platform.Tenants.SingleAsync(t => t.Id == TenantId, ct);
        if (currency != platformTenant.BaseCurrencyCode && await CurrencyLockedAsync(ct))
        {
            throw new DomainException("onboarding.currency_locked", "The base currency cannot change once documents exist.");
        }
        platformTenant.ChangeRegion(currency, language, region.TimeZone!);
        await platform.SaveChangesAsync(ct);
        directory.Invalidate(TenantId);

        if (await app.Organizations.FirstOrDefaultAsync(ct) is { } organization)
        {
            organization.ChangeBaseCurrency(currency);
        }
        await SetAsync(FiscalYearStartKey, region.FiscalYearStartMonth, ct);
        await MarkAsync(2, ct);
        await app.SaveChangesAsync(ct);
    }

    // Step 3: rename the main branch and store, add more within the plan's limits.
    public async Task SavePlacesAsync(OnboardingPlaces places, CancellationToken ct = default)
    {
        var branches = await app.Branches.ToListAsync(ct);
        var stores = await app.Warehouses.ToListAsync(ct);
        var branchByCode = branches.ToDictionary(b => b.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var item in places.Branches ?? [])
        {
            var names = Names(item.NameEn, item.NameAr, "onboarding.branch_name", 200);
            if (item.Id is { } id)
            {
                var branch = branches.SingleOrDefault(b => b.Id == id) ?? throw new DomainException("onboarding.unknown_branch", "One of the branches does not exist.");
                branch.Rename(names);
                continue;
            }
            var code = Code(item.Code);
            if (branchByCode.ContainsKey(code)) throw new DomainException("onboarding.duplicate_code", $"A branch with code {code} already exists.");
            var created = new Branch(code, names);
            app.Branches.Add(created);
            branches.Add(created);
            branchByCode[code] = created;
        }
        await EnsureWithinAsync(PlatformCatalog.Limits.Branches, branches.Count, "plan.branch_limit", "branches", ct);

        var storeCodes = stores.Select(w => w.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in places.Warehouses ?? [])
        {
            var names = Names(item.NameEn, item.NameAr, "onboarding.store_name", 200);
            if (item.Id is { } id)
            {
                var store = stores.SingleOrDefault(w => w.Id == id) ?? throw new DomainException("onboarding.unknown_store", "One of the stores does not exist.");
                store.Rename(names);
                continue;
            }
            var code = Code(item.Code);
            if (!storeCodes.Add(code)) throw new DomainException("onboarding.duplicate_code", $"A store with code {code} already exists.");
            var branch = (item.BranchId is { } branchId ? branches.SingleOrDefault(b => b.Id == branchId) : null)
                ?? (item.BranchCode is { } branchCode ? branchByCode.GetValueOrDefault(branchCode.Trim()) : null)
                ?? throw new DomainException("onboarding.unknown_branch", "Each new store needs one of the organization's branches.");
            var created = new Warehouse(code, names, branch.Id);
            app.Warehouses.Add(created);
            stores.Add(created);
        }
        await EnsureWithinAsync(PlatformCatalog.Limits.Warehouses, stores.Count, "plan.warehouse_limit", "stores", ct);

        await MarkAsync(3, ct);
        await app.SaveChangesAsync(ct);
    }

    // Step 4: switch optional modules on or off, within the plan.
    public async Task SaveModulesAsync(OnboardingModules modules, CancellationToken ct = default)
    {
        var inPlan = await limits.ModulesAsync(TenantId, ct);
        var known = TenantModules().ToDictionary(m => m.Code, StringComparer.OrdinalIgnoreCase); // clients may camel-case the keys
        var rows = await app.TenantModules.ToListAsync(ct);

        foreach (var (key, on) in modules.Modules ?? new Dictionary<string, bool>())
        {
            if (!known.TryGetValue(key, out var spec)) throw new DomainException("module.unknown", $"There is no module {key}.");
            var code = spec.Code;
            if (spec.IsCore)
            {
                if (!on) throw new DomainException("module.core", $"{code} is always on.");
                continue;
            }
            if (on && !inPlan.Contains(code)) throw new DomainException("module.not_in_plan", $"{code} is not in your plan. Upgrade to use it.");

            var row = rows.SingleOrDefault(r => r.ModuleCode == code);
            if (row is null)
            {
                app.TenantModules.Add(new TenantModule(code, on));
            }
            else if (on)
            {
                if (!row.IsEnabled) row.Enable();
            }
            else
            {
                row.Disable();
            }
        }

        await MarkAsync(4, ct);
        await app.SaveChangesAsync(ct);
        accessStore.InvalidateTenant(TenantId); // every member's effective permissions change
    }

    public async Task CompleteStepAsync(int step, CancellationToken ct = default)
    {
        if (step == 1) throw new DomainException("onboarding.profile_required", "The organization profile cannot be skipped.");
        if (step is < 1 or > 5) throw new DomainException("onboarding.step", "The wizard has steps 1 to 5.");
        await MarkAsync(step, ct);
        await app.SaveChangesAsync(ct);
    }

    // ---- helpers ----

    private static IEnumerable<PlatformCatalog.ModuleSpec> TenantModules() =>
        PlatformCatalog.AllModules.Where(m => m.Code != PlatformCatalog.Modules.Platform);

    private async Task<bool> CurrencyLockedAsync(CancellationToken ct) =>
        await app.Requests.AnyAsync(ct) || await app.PurchaseOrders.AnyAsync(ct) || await app.GoodsReceipts.AnyAsync(ct)
        || await app.InventoryTransactions.AnyAsync(ct);

    private async Task EnsureWithinAsync(string limitKey, int count, string code, string what, CancellationToken ct)
    {
        if (await limits.GetAsync(TenantId, limitKey, ct) is { } max && count > max)
        {
            throw new DomainException(code, $"Your plan allows {max} {what}. Upgrade the plan to add more.");
        }
    }

    private async Task<IReadOnlyList<int>> CompletedStepsAsync(CancellationToken ct)
    {
        var json = await app.OrganizationSettings.AsNoTracking().Where(s => s.Key == CompletedStepsKey).Select(s => s.ValueJson).SingleOrDefaultAsync(ct);
        if (json is null) return [];
        var value = JsonDocument.Parse(json).RootElement.GetProperty("value");
        return value.EnumerateArray().Select(e => e.GetInt32()).Order().ToList();
    }

    private async Task<int> FiscalYearStartAsync(CancellationToken ct)
    {
        var json = await app.OrganizationSettings.AsNoTracking().Where(s => s.Key == FiscalYearStartKey).Select(s => s.ValueJson).SingleOrDefaultAsync(ct);
        return json is not null && JsonDocument.Parse(json).RootElement.TryGetProperty("value", out var v) && v.TryGetInt32(out var month) ? month : 1;
    }

    private async Task MarkAsync(int step, CancellationToken ct)
    {
        var steps = (await CompletedStepsAsync(ct)).ToHashSet();
        if (steps.Add(step))
        {
            await SetAsync(CompletedStepsKey, steps.Order().ToArray(), ct);
        }
    }

    /// <summary>Organization settings are JSON objects; plain values are wrapped as {"value": …}.</summary>
    private async Task SetAsync(string key, object value, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(new { value });
        var setting = await app.OrganizationSettings.SingleOrDefaultAsync(s => s.Key == key, ct);
        if (setting is null)
        {
            app.OrganizationSettings.Add(new OrganizationSetting(key, json));
        }
        else
        {
            setting.Set(json);
        }
    }

    private static TranslatedText Names(string? english, string? arabic, string code, int max)
    {
        if (string.IsNullOrWhiteSpace(english) || english.Trim().Length > max || arabic?.Trim().Length > max)
        {
            throw new DomainException(code, $"An English name is required ({max} characters at most).");
        }
        var names = new Dictionary<string, string> { ["en"] = english.Trim() };
        if (!string.IsNullOrWhiteSpace(arabic)) names["ar"] = arabic.Trim();
        return new TranslatedText(names);
    }

    private static string Code(string? code)
    {
        var value = (code ?? "").Trim().ToUpperInvariant();
        if (!CodePattern().IsMatch(value)) throw new DomainException("onboarding.code", "Codes use 1 to 20 letters, digits, - or _.");
        return value;
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("^[A-Z0-9_-]{1,20}$")]
    private static partial Regex CodePattern();
}
