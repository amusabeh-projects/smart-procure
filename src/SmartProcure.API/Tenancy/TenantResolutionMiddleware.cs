using System.Security.Claims;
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
/// Layer 1 of tenant isolation. The tenant comes only from the validated JWT "tid" claim.
/// Suspended tenants are refused; read-only tenants may only read.
/// </summary>
public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, ITenantContextSetter setter, ITenantDirectory directory)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var raw = http.User.FindFirstValue(SmartProcureClaims.TenantId);
            if (raw is not null)
            {
                if (!Guid.TryParse(raw, out var tenantId))
                {
                    http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                var tenant = await directory.GetAsync(tenantId, http.RequestAborted);
                if (tenant is null || tenant.State == TenantState.Suspended)
                {
                    http.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }

                if (tenant.State == TenantState.ReadOnly && !HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method))
                {
                    http.Response.StatusCode = StatusCodes.Status423Locked;
                    return;
                }

                setter.SetTenant(tenantId, tenant.State);
            }
        }

        await next(http);
    }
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
