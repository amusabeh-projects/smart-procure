using System.Globalization;
using System.Security.Claims;
using SmartProcure.API.Authorization;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;

namespace SmartProcure.API.Tenancy;

public static class SmartProcureClaims
{
    public const string TenantId = "tid";
    public const string MembershipId = "mid";
    public const string PermissionsVersion = "pv";
    public const string SessionId = "sid";
    public const string AuthMethods = "amr";
}

/// <summary>
/// Layer 1 of tenant isolation, and the gate before authorization (Phase 3 spec sections 1 and 6).
/// The tenant comes only from the validated JWT "tid" claim. For endpoints that act on organization data it also
/// applies the tenant state (Suspended 403, ReadOnly 423 on writes), loads the member's access, and refuses a token
/// whose pv is older than the member's PermissionsVersion (401 permissions_changed, so the client refreshes).
/// Account endpoints (sign-out, /me, sessions…) keep working in a suspended or read-only organization.
/// </summary>
public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, ITenantContextSetter setter, ITenantDirectory directory, IMemberAccessStore accessStore,
        CurrentAccess current)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var tenantEndpoint = http.GetEndpoint().IsTenantEndpoint();
            var raw = http.User.FindFirstValue(SmartProcureClaims.TenantId);
            if (raw is null)
            {
                if (tenantEndpoint)
                {
                    await AccessProblems.WriteAsync(http, StatusCodes.Status403Forbidden, AccessProblems.TenantRequired);
                    return;
                }
            }
            else
            {
                if (!Guid.TryParse(raw, out var tenantId))
                {
                    http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                var tenant = await directory.GetAsync(tenantId, http.RequestAborted);
                if (tenant is null)
                {
                    await AccessProblems.WriteAsync(http, StatusCodes.Status403Forbidden, AccessProblems.NoMembership);
                    return;
                }

                if (tenantEndpoint && tenant.State == TenantState.Suspended)
                {
                    await AccessProblems.WriteAsync(http, StatusCodes.Status403Forbidden, AccessProblems.TenantSuspended);
                    return;
                }

                if (tenantEndpoint && tenant.State == TenantState.ReadOnly && !IsRead(http.Request.Method))
                {
                    await AccessProblems.WriteAsync(http, StatusCodes.Status423Locked, AccessProblems.TenantReadOnly);
                    return;
                }

                setter.SetTenant(tenantId, tenant.State);

                if (tenantEndpoint)
                {
                    var access = Guid.TryParse(http.User.FindFirstValue(SmartProcureClaims.MembershipId), out var membershipId)
                        ? await accessStore.GetAsync(tenantId, membershipId, http.RequestAborted)
                        : null;
                    if (access is not { IsActive: true })
                    {
                        await AccessProblems.WriteAsync(http, StatusCodes.Status403Forbidden, AccessProblems.NoMembership);
                        return;
                    }

                    var pv = int.TryParse(http.User.FindFirstValue(SmartProcureClaims.PermissionsVersion), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var version) ? version : -1;
                    if (pv != access.PermissionsVersion)
                    {
                        http.Response.Headers.WWWAuthenticate = "Bearer error=\"invalid_token\", error_description=\"permissions_changed\"";
                        await AccessProblems.WriteAsync(http, StatusCodes.Status401Unauthorized, AccessProblems.PermissionsChanged);
                        return;
                    }

                    current.Access = access;
                }
            }
        }

        await next(http);
    }

    private static bool IsRead(string method) => HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
}

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public Guid? UserAccountId =>
        Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.FindFirstValue("sub"), out var id) ? id : null;

    public Guid? MembershipId =>
        Guid.TryParse(User?.FindFirstValue(SmartProcureClaims.MembershipId), out var id) ? id : null;
}
