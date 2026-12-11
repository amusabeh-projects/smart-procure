using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Platform;

namespace SmartProcure.API.Authorization;

// Every endpoint declares exactly one access level (an architecture test reads this metadata):
//   AllowAnonymous()         no token (rate-limited)
//   RequireSignedIn()        any signed-in account; works without an organization and in a suspended one (/me, sessions…)
//   RequireMember()          an active member of the token's organization, no particular permission (/me/permissions)
//   RequirePermission(code)  an active member who holds the permission, with its module on and in the plan
// Anything else falls to the fallback policy (signed in), and the architecture test fails the build.

/// <summary>Endpoint metadata: the permission this endpoint needs.</summary>
public sealed record RequiredPermission(string Code);

/// <summary>Endpoint metadata: any active member of the current organization.</summary>
public sealed class MemberEndpoint
{
    public static readonly MemberEndpoint Instance = new();
}

/// <summary>Endpoint metadata: the account itself; no organization needed and tenant-state rules do not apply.</summary>
public sealed class AccountEndpoint
{
    public static readonly AccountEndpoint Instance = new();
}

public sealed record PermissionRequirement(string Code) : IAuthorizationRequirement;

public sealed class MemberRequirement : IAuthorizationRequirement
{
    public static readonly MemberRequirement Instance = new();
}

public static class AccessConventions
{
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission) where TBuilder : IEndpointConventionBuilder
    {
        if (!PlatformCatalog.AllPermissions.Contains(permission))
        {
            throw new InvalidOperationException($"'{permission}' is not in PlatformCatalog.Permissions.");
        }
        builder.WithMetadata(new RequiredPermission(permission));
        return builder.RequireAuthorization(new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permission))
            .Build());
    }

    public static TBuilder RequireMember<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder
    {
        builder.WithMetadata(MemberEndpoint.Instance);
        return builder.RequireAuthorization(new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(MemberRequirement.Instance)
            .Build());
    }

    public static TBuilder RequireSignedIn<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder
    {
        builder.WithMetadata(AccountEndpoint.Instance);
        return builder.RequireAuthorization();
    }

    /// <summary>True for endpoints that act on organization data (tenant-state rules and the pv check apply).</summary>
    public static bool IsTenantEndpoint(this Endpoint? endpoint) =>
        endpoint?.Metadata.GetMetadata<RequiredPermission>() is not null || endpoint?.Metadata.GetMetadata<MemberEndpoint>() is not null;
}

/// <summary>Checks the four rules of spec section 6 against the access the middleware loaded (no database call here).</summary>
public sealed class AccessAuthorizationHandler(ICurrentAccess current) : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        foreach (var requirement in context.PendingRequirements.ToList())
        {
            var access = current.Access;
            switch (requirement)
            {
                case MemberRequirement when access is { IsActive: true }:
                    context.Succeed(requirement);
                    break;
                case MemberRequirement:
                    context.Fail(new AuthorizationFailureReason(this, AccessProblems.NoMembership));
                    break;
                case PermissionRequirement when access is not { IsActive: true }:
                    context.Fail(new AuthorizationFailureReason(this, AccessProblems.NoMembership));
                    break;
                case PermissionRequirement p when !access!.ModuleEnabled(p.Code):
                    context.Fail(new AuthorizationFailureReason(this, AccessProblems.ModuleDisabled));
                    break;
                case PermissionRequirement p when !access!.Has(p.Code):
                    context.Fail(new AuthorizationFailureReason(this, AccessProblems.Forbidden));
                    break;
                case PermissionRequirement:
                    context.Succeed(requirement);
                    break;
            }
        }
        return Task.CompletedTask;
    }
}

/// <summary>Turns a refused permission into a problem-details 403 with a stable code instead of an empty response.</summary>
public sealed class ProblemAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext http, AuthorizationPolicy policy, PolicyAuthorizationResult result)
    {
        if (result.Forbidden && result.AuthorizationFailure?.FailureReasons.FirstOrDefault()?.Message is { } code)
        {
            await AccessProblems.WriteAsync(http, StatusCodes.Status403Forbidden, code);
            return;
        }
        await _default.HandleAsync(next, http, policy, result);
    }
}

public static class AccessProblems
{
    public const string Forbidden = "auth.forbidden";
    public const string ModuleDisabled = "module.disabled";
    public const string NoMembership = "auth.no_membership";
    public const string TenantRequired = "auth.tenant_required";
    public const string PermissionsChanged = "auth.permissions_changed";
    public const string TenantSuspended = "tenant.suspended";
    public const string TenantReadOnly = "tenant.read_only";
    public const string ScopeForbidden = "scope.forbidden";

    private static readonly Dictionary<string, string> Titles = new()
    {
        [Forbidden] = "You do not have permission to do this.",
        [ModuleDisabled] = "This module is not switched on for your organization or not in its plan.",
        [NoMembership] = "You are not an active member of this organization.",
        [TenantRequired] = "Choose an organization first.",
        [PermissionsChanged] = "Your permissions changed. Refresh your session.",
        [TenantSuspended] = "This organization is suspended.",
        [TenantReadOnly] = "This organization is read-only; changes are not allowed.",
        [ScopeForbidden] = "This record is outside the branches, departments or stores you work with.",
    };

    public static async Task WriteAsync(HttpContext http, int status, string code, string? title = null)
    {
        http.Response.StatusCode = status;
        var details = new ProblemDetails { Status = status, Title = title ?? Titles.GetValueOrDefault(code, code) };
        details.Extensions["code"] = code;
        await http.RequestServices.GetRequiredService<IProblemDetailsService>()
            .WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = details });
    }
}
