namespace SmartProcure.Application.Abstractions;

// Phase 3 spec section 4: a five-step wizard that confirms what the industry template guessed. Every step after the
// first can be skipped; progress lives in the onboarding.completedSteps organization setting.

public sealed record OnboardingProfile(string NameEn, string? NameAr, string? LegalName, string? TaxNumber);

public sealed record OnboardingRegion(string BaseCurrency, string Language, string TimeZone, int FiscalYearStartMonth);

public sealed record OnboardingPlace(Guid? Id, string? Code, string NameEn, string? NameAr);

public sealed record OnboardingStore(Guid? Id, string? Code, string NameEn, string? NameAr, Guid? BranchId, string? BranchCode);

public sealed record OnboardingPlaces(IReadOnlyList<OnboardingPlace>? Branches, IReadOnlyList<OnboardingStore>? Warehouses);

public sealed record OnboardingModules(IReadOnlyDictionary<string, bool> Modules);

public sealed record LimitUse(int Used, int? Max);

public sealed record ModuleState(string Code, bool Core, bool InPlan, bool Enabled);

public sealed record StoreState(Guid Id, string Code, string NameEn, string? NameAr);

public sealed record BranchState(Guid Id, string Code, string NameEn, string? NameAr, IReadOnlyList<StoreState> Warehouses);

public sealed record RegionState(string BaseCurrency, bool CurrencyLocked, string Language, string TimeZone, int FiscalYearStartMonth);

public sealed record OnboardingState(
    IReadOnlyList<int> CompletedSteps,
    OnboardingProfile Profile,
    RegionState Region,
    IReadOnlyList<BranchState> Branches,
    IReadOnlyList<ModuleState> Modules,
    IReadOnlyDictionary<string, LimitUse> Limits);

public interface IOnboardingService
{
    Task<OnboardingState> GetAsync(CancellationToken ct = default);

    Task SaveProfileAsync(OnboardingProfile profile, CancellationToken ct = default);

    Task SaveRegionAsync(OnboardingRegion region, CancellationToken ct = default);

    Task SavePlacesAsync(OnboardingPlaces places, CancellationToken ct = default);

    Task SaveModulesAsync(OnboardingModules modules, CancellationToken ct = default);

    /// <summary>Step 5 (invitations go through /members/invitations), or skipping steps 2 to 5.</summary>
    Task CompleteStepAsync(int step, CancellationToken ct = default);
}

/// <summary>Plan limits shared by members and onboarding. No current plan means no limit.</summary>
public interface IPlanLimits
{
    Task<int?> GetAsync(Guid tenantId, string limitKey, CancellationToken ct = default);

    Task<IReadOnlySet<string>> ModulesAsync(Guid tenantId, CancellationToken ct = default);
}
