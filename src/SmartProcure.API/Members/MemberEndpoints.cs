using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using SmartProcure.API.Auth;
using SmartProcure.API.Authorization;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using P = SmartProcure.Domain.Platform.PlatformCatalog.Permissions;

namespace SmartProcure.API.Members;

/// <summary>Members, roles and invitations (Phase 3 spec section 5).</summary>
public static class MemberEndpoints
{
    public sealed record RolesRequest(IReadOnlyList<RoleGrant> Roles);

    public sealed record MakeOwnerRequest(bool Transfer);

    public sealed record InvitationTokenRequest(string Token);

    public sealed record AcceptRequest(string Token, string? DisplayName, string? Password);

    public static IEndpointRouteBuilder MapMemberEndpoints(this IEndpointRouteBuilder app)
    {
        var members = app.MapGroup("/api/v1/members").WithTags("Members");

        members.MapGet("/", async (MemberStatus? status, string? search, IMemberService service, HttpContext http, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(new MemberFilter(status, search, Language(http)), ct)))
            .RequirePermission(P.OrganizationUserView);

        members.MapPost("/invitations", async (InviteRequest request, IMemberService service, CancellationToken ct) =>
        {
            var id = await service.InviteAsync(request, ct);
            return Results.Created($"/api/v1/members/{id}", new { id });
        }).RequirePermission(P.OrganizationUserManage);

        members.MapPost("/invitations/{id:guid}/resend", async (Guid id, IMemberService service, CancellationToken ct) =>
            await service.ResendInvitationAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(P.OrganizationUserManage);

        members.MapPut("/{id:guid}/roles", async (Guid id, RolesRequest request, IMemberService service, CancellationToken ct) =>
            await service.ReplaceRolesAsync(id, request.Roles, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(P.OrganizationRoleManage);

        members.MapPost("/{id:guid}/disable", async (Guid id, IMemberService service, CancellationToken ct) =>
            await service.DisableAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(P.OrganizationUserManage);

        members.MapPost("/{id:guid}/enable", async (Guid id, IMemberService service, CancellationToken ct) =>
            await service.EnableAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(P.OrganizationUserManage);

        // Owner only (checked in the service); the new owner must have MFA on.
        members.MapPost("/{id:guid}/make-owner", async (Guid id, MakeOwnerRequest? request, IMemberService service, CancellationToken ct) =>
            await service.MakeOwnerAsync(id, request?.Transfer ?? false, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(P.OrganizationUserManage);

        // The roles the invite and role forms offer.
        app.MapGet("/api/v1/roles", async (IMemberService service, HttpContext http, CancellationToken ct) =>
            Results.Ok(await service.ListRolesAsync(Language(http), ct)))
            .WithTags("Members")
            .RequirePermission(P.OrganizationUserView);

        // The invitee's side. The token travels in the body, never the path, so it stays out of request logs.
        var invitations = app.MapGroup("/api/v1/auth/invitations").WithTags("Auth");

        invitations.MapPost("/preview", async (InvitationTokenRequest request, IInvitationService service, CancellationToken ct) =>
            await service.GetAsync(request.Token, ct) is { } info
                ? Results.Ok(info)
                : Problem(StatusCodes.Status404NotFound, "invite.invalid", "This invitation link is invalid, used or expired. Ask for a new one."))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.SignInPolicy);

        // Anonymous for a new person; someone with an account calls it signed in as the invited email.
        invitations.MapPost("/accept", async (AcceptRequest request, IInvitationService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            Guid? signedIn = Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
            try
            {
                var tenantId = await service.AcceptAsync(request.Token, signedIn, new AcceptInvitation(request.DisplayName, request.Password), ct);
                return Results.Ok(new { status = "joined", tenantId });
            }
            catch (DomainException e) when (e.Code is "invite.invalid" or "invite.sign_in_required" or "invite.wrong_account")
            {
                var status = e.Code switch
                {
                    "invite.sign_in_required" => StatusCodes.Status401Unauthorized,
                    "invite.wrong_account" => StatusCodes.Status403Forbidden,
                    _ => StatusCodes.Status404NotFound,
                };
                return Problem(status, e.Code, e.Message);
            }
        }).AllowAnonymous().RequireRateLimiting(AuthEndpoints.SignInPolicy);

        return app;
    }

    private static string Language(HttpContext http) =>
        http.Request.Headers.AcceptLanguage.ToString().StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";

    private static IResult Problem(int status, string code, string title) =>
        Results.Problem(new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } });
}
