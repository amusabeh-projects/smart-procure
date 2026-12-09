namespace SmartProcure.Application.Abstractions;

/// <param name="OrganizationName">Shown in the app; also the platform tenant name.</param>
/// <param name="Slug">Lowercase letters, digits and single hyphens, 3–63 characters; unique across the platform.</param>
/// <param name="OwnerUserAccountId">The already registered account that becomes the Owner member.</param>
public sealed record ProvisionTenantRequest(
    string OrganizationName,
    string Slug,
    string IndustryCode,
    string CountryCode,
    string BaseCurrencyCode,
    string DefaultLanguage,
    string TimeZone,
    Guid OwnerUserAccountId,
    string OwnerDisplayName,
    string PlanCode = "FreeTrial");

public sealed record ProvisionedTenant(Guid TenantId, Guid OwnerMembershipId, Guid MainBranchId, Guid MainWarehouseId, string TemplateUsed);

/// <summary>
/// Creates a working tenant (spec 7.3): the platform rows (tenant, subscription), then everything inside the tenant in
/// one transaction with the session context set to the new tenant — organization, modules from the plan, a main branch
/// and store, units, categories, roles with permissions, the owner membership, numbering sequences, workflows and
/// request types from the industry template. If the tenant part fails, the platform rows are removed again.
/// </summary>
public interface ITenantProvisioningService
{
    Task<ProvisionedTenant> ProvisionAsync(ProvisionTenantRequest request, CancellationToken ct = default);
}
