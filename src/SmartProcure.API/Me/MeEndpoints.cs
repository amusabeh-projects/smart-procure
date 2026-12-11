using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using SmartProcure.API.Authorization;
using SmartProcure.API.Tenancy;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.API.Me;

/// <summary>/me (Phase 3 spec section 6): who I am, where I am, what I may do.</summary>
public static class MeEndpoints
{
    public sealed record ScopeDto(bool All, IReadOnlyCollection<Guid> Branches, IReadOnlyCollection<Guid> Departments, IReadOnlyCollection<Guid> Warehouses, bool Own);

    public sealed record MyPermissions(int Pv, IReadOnlyList<string> Permissions, IReadOnlyDictionary<string, ScopeDto> Scopes, IReadOnlyList<string> Modules);

    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/api/v1/me").WithTags("Me");

        // Account, current organization and memberships for the switcher. Works in a suspended organization too.
        me.MapGet("/", async (IMeService service, ClaimsPrincipal user, CancellationToken ct) =>
            await service.GetAsync(UserId(user), TenantId(user), ct) is { } result ? Results.Ok(result) : Results.Unauthorized())
            .RequireSignedIn();

        me.MapPatch("/", async (MeUpdate update, IMeService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            await service.UpdateAsync(UserId(user), TenantId(user), MembershipId(user), update, ct);
            return Results.NoContent();
        }).RequireSignedIn();

        // Effective permissions for the menu and buttons. The API still checks every call.
        me.MapGet("/permissions", (ICurrentAccess current) =>
        {
            var access = current.Access!; // RequireMember guarantees it
            var permissions = access.Permissions.Keys.Order(StringComparer.Ordinal).ToList();
            var scopes = access.Permissions.ToDictionary(kv => kv.Key, kv => new ScopeDto(kv.Value.All,
                kv.Value.Branches.Order().ToList(), kv.Value.Departments.Order().ToList(), kv.Value.Warehouses.Order().ToList(), kv.Value.Own));
            return Results.Ok(new MyPermissions(access.PermissionsVersion, permissions, scopes, access.EnabledModules.Order(StringComparer.Ordinal).ToList()));
        }).RequireMember();

        return app;
    }

    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    private static Guid? TenantId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(SmartProcureClaims.TenantId), out var id) ? id : null;

    private static Guid? MembershipId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(SmartProcureClaims.MembershipId), out var id) ? id : null;
}
