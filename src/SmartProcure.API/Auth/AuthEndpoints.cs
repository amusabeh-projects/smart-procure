using SmartProcure.API.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Tenancy;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.API.Auth;

/// <summary>Phase 3 step 1: sign-in, refresh, sign-out, sessions and organization switch (spec sections 1, 2 and 7).</summary>
public static class AuthEndpoints
{
    public const string RefreshCookie = "__Host-sp_rt";
    public const string SignInPolicy = "auth-sign-in";
    public const string RefreshPolicy = "auth-refresh";
    public const string EmailPolicy = "auth-email";
    public const string RegisterPolicy = "auth-register";
    public const string LookupPolicy = "auth-lookup";

    public sealed record SignInRequest(string Email, string Password);
    public sealed record SwitchTenantRequest(Guid TenantId);
    public sealed record TokenResponse(string AccessToken, DateTime ExpiresAt, Guid? TenantId);
    public sealed record NextStep(string Status, string Challenge);
    public sealed record MfaVerifyRequest(string Challenge, string Code);
    public sealed record MfaSetupRequest(string? Challenge);
    public sealed record MfaEnableRequest(string Code, string? Challenge);
    public sealed record MfaDisableRequest(string Password, string Code);
    public sealed record MfaEnabledResponse(IReadOnlyList<string> RecoveryCodes, TokenResponse? Session);
    public sealed record EmailRequest(string Email);
    public sealed record RegisterRequest(string Name, string Email, string Password, string OrganizationName, string Slug,
        string IndustryCode, string CountryCode, string? TimeZone, string? CaptchaToken);
    public sealed record TokenRequest(string Token);
    public sealed record ResetPasswordRequest(string Token, string NewPassword);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/v1/auth").WithTags("Auth");

        auth.MapPost("/sign-in", async (SignInRequest request, IAuthService service, HttpContext http, CancellationToken ct) =>
        {
            var result = await service.SignInAsync(request.Email, request.Password, Client(http), ct);
            return result.Status switch
            {
                SignInStatus.Succeeded => Tokens(http, result.Tokens!),
                SignInStatus.LockedOut => Problem(StatusCodes.Status423Locked, "auth.locked", "Too many attempts. Try again in 15 minutes."),
                SignInStatus.EmailUnconfirmed => Problem(StatusCodes.Status403Forbidden, "auth.email_unconfirmed", "Confirm your email first."),
                SignInStatus.MfaRequired => Results.Accepted(value: new NextStep("mfa_required", result.Challenge!)),
                SignInStatus.MfaSetupRequired => Results.Accepted(value: new NextStep("mfa_setup_required", result.Challenge!)),
                _ => Problem(StatusCodes.Status401Unauthorized, "auth.invalid_credentials", "The email or password is incorrect."),
            };
        }).AllowAnonymous().RequireRateLimiting(SignInPolicy);

        // Second step: an authenticator code or a recovery code, with the challenge from sign-in.
        auth.MapPost("/mfa/verify", async (MfaVerifyRequest request, IAuthService service, HttpContext http, CancellationToken ct) =>
        {
            var result = await service.VerifyMfaAsync(request.Challenge, request.Code, Client(http), ct);
            return result.Status switch
            {
                SignInStatus.Succeeded => Tokens(http, result.Tokens!),
                SignInStatus.LockedOut => Problem(StatusCodes.Status423Locked, "auth.locked", "Too many attempts. Try again in 15 minutes."),
                _ => Problem(StatusCodes.Status401Unauthorized, "auth.mfa_invalid", "The code is incorrect or this sign-in step has expired."),
            };
        }).AllowAnonymous().RequireRateLimiting(SignInPolicy);

        // Setup works for a signed-in person, or with the setup challenge an Owner gets on a first sign-in.
        auth.MapPost("/mfa/setup", async (MfaSetupRequest? request, IAuthService service, ClaimsPrincipal user, CancellationToken ct) =>
            Results.Ok(await service.StartMfaSetupAsync(SignedInUserId(user), request?.Challenge, ct)))
            .AllowAnonymous().RequireRateLimiting(SignInPolicy);

        auth.MapPost("/mfa/enable", async (MfaEnableRequest request, IAuthService service, ClaimsPrincipal user, HttpContext http, CancellationToken ct) =>
        {
            var enabled = await service.EnableMfaAsync(SignedInUserId(user), request.Challenge, request.Code, Client(http), ct);
            if (enabled is null)
            {
                return Problem(StatusCodes.Status400BadRequest, "auth.mfa_invalid", "The code is incorrect. Check the time on your phone and try again.");
            }
            if (enabled.Tokens is { } tokens)
            {
                SetCookie(http, tokens);
                return Results.Ok(new MfaEnabledResponse(enabled.RecoveryCodes, new TokenResponse(tokens.AccessToken, tokens.AccessTokenExpiresAt, tokens.TenantId)));
            }
            return Results.Ok(new MfaEnabledResponse(enabled.RecoveryCodes, null));
        }).AllowAnonymous().RequireRateLimiting(SignInPolicy);

        auth.MapPost("/mfa/disable", async (MfaDisableRequest request, IAuthService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            await service.DisableMfaAsync(UserId(user), request.Password, request.Code, ct);
            return Results.NoContent();
        }).RequireSignedIn();

        // Self-registration: account + trial organization. The answer is the same whether or not the email already has an account.
        auth.MapPost("/register", async (RegisterRequest r, IRegistrationService service, HttpContext http, CancellationToken ct) =>
        {
            await service.RegisterAsync(new RegistrationRequest(r.Name, r.Email, r.Password, r.OrganizationName, r.Slug, r.IndustryCode,
                r.CountryCode, r.TimeZone, r.CaptchaToken, http.Connection.RemoteIpAddress?.ToString()), ct);
            return Results.Accepted(value: new { status = "confirmation_sent" });
        }).AllowAnonymous().RequireRateLimiting(RegisterPolicy);

        auth.MapGet("/slug-available", async (string slug, IRegistrationService service, CancellationToken ct) =>
            Results.Ok(await service.CheckSlugAsync(slug, ct))).AllowAnonymous().RequireRateLimiting(LookupPolicy);

        // Email confirmation and password recovery. The request endpoints always answer 202, whether the email exists or not.
        auth.MapPost("/resend-confirmation", async (EmailRequest request, IAccountRecoveryService service, CancellationToken ct) =>
        {
            await service.RequestEmailConfirmationAsync(request.Email, ct);
            return Results.Accepted();
        }).AllowAnonymous().RequireRateLimiting(EmailPolicy);

        auth.MapPost("/confirm-email", async (TokenRequest request, IAccountRecoveryService service, CancellationToken ct) =>
            await service.ConfirmEmailAsync(request.Token, ct)
                ? Results.NoContent()
                : Problem(StatusCodes.Status400BadRequest, "auth.link_invalid", "This link is invalid or has expired. Ask for a new one."))
            .AllowAnonymous().RequireRateLimiting(SignInPolicy);

        auth.MapPost("/forgot-password", async (EmailRequest request, IAccountRecoveryService service, CancellationToken ct) =>
        {
            await service.RequestPasswordResetAsync(request.Email, ct);
            return Results.Accepted();
        }).AllowAnonymous().RequireRateLimiting(EmailPolicy);

        auth.MapPost("/reset-password", async (ResetPasswordRequest request, IAccountRecoveryService service, CancellationToken ct) =>
            await service.ResetPasswordAsync(request.Token, request.NewPassword, ct)
                ? Results.NoContent()
                : Problem(StatusCodes.Status400BadRequest, "auth.link_invalid", "This link is invalid or has expired. Ask for a new one."))
            .AllowAnonymous().RequireRateLimiting(SignInPolicy);

        auth.MapPost("/change-password", async (ChangePasswordRequest request, IAccountRecoveryService service, ClaimsPrincipal user, CancellationToken ct) =>
            await service.ChangePasswordAsync(UserId(user), SessionId(user), request.CurrentPassword, request.NewPassword, ct)
                ? Results.NoContent()
                : Problem(StatusCodes.Status400BadRequest, "auth.invalid_credentials", "The current password is incorrect."))
            .RequireSignedIn();

        auth.MapPost("/refresh", async (IAuthService service, HttpContext http, CancellationToken ct) =>
        {
            if (!FromApp(http)) return Problem(StatusCodes.Status400BadRequest, "auth.csrf", "Missing X-Requested-With header.");
            var result = await service.RefreshAsync(http.Request.Cookies[RefreshCookie] ?? "", Client(http), ct);
            switch (result.Status)
            {
                case RefreshStatus.Succeeded:
                    return Tokens(http, result.Tokens!);
                case RefreshStatus.InProgress:
                    return Problem(StatusCodes.Status409Conflict, "auth.refresh_in_progress", "Another request is refreshing this session. Retry shortly.");
                default:
                    ClearCookie(http);
                    return Problem(StatusCodes.Status401Unauthorized, "auth.session_expired", "Your session has ended. Sign in again.");
            }
        }).AllowAnonymous().RequireRateLimiting(RefreshPolicy);

        auth.MapPost("/sign-out", async (IAuthService service, HttpContext http, CancellationToken ct) =>
        {
            if (!FromApp(http)) return Problem(StatusCodes.Status400BadRequest, "auth.csrf", "Missing X-Requested-With header.");
            await service.SignOutAsync(http.Request.Cookies[RefreshCookie], ct);
            ClearCookie(http);
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapGet("/sessions", async (IAuthService service, ClaimsPrincipal user, CancellationToken ct) =>
            Results.Ok(await service.ListSessionsAsync(UserId(user), SessionId(user), ct))).RequireSignedIn();

        auth.MapDelete("/sessions/{sessionId:guid}", async (Guid sessionId, IAuthService service, ClaimsPrincipal user, CancellationToken ct) =>
            await service.RevokeSessionAsync(UserId(user), sessionId, ct) ? Results.NoContent() : Results.NotFound()).RequireSignedIn();

        auth.MapPost("/switch-tenant", async (SwitchTenantRequest request, IAuthService service, ClaimsPrincipal user, HttpContext http, CancellationToken ct) =>
        {
            var mfaUsed = user.FindAll(SmartProcureClaims.AuthMethods).Any(c => c.Value == "mfa");
            var tokens = await service.SwitchTenantAsync(UserId(user), SessionId(user) ?? Guid.Empty, request.TenantId, mfaUsed, Client(http), ct);
            return tokens is null
                ? Problem(StatusCodes.Status403Forbidden, "auth.no_membership", "You are not an active member of that organization.")
                : Tokens(http, tokens);
        }).RequireSignedIn();

        return app;
    }

    private static IResult Tokens(HttpContext http, SessionTokens tokens)
    {
        SetCookie(http, tokens);
        return Results.Ok(new TokenResponse(tokens.AccessToken, tokens.AccessTokenExpiresAt, tokens.TenantId));
    }

    private static void SetCookie(HttpContext http, SessionTokens tokens)
    {
        http.Response.Cookies.Append(RefreshCookie, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = tokens.RefreshTokenExpiresAt,
            IsEssential = true,
        });
        http.Response.Headers.CacheControl = "no-store";
    }

    private static void ClearCookie(HttpContext http) =>
        http.Response.Cookies.Delete(RefreshCookie, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" });

    /// <summary>The cookie endpoints also require this header, which a cross-site form cannot send.</summary>
    private static bool FromApp(HttpContext http) => http.Request.Headers.ContainsKey("X-Requested-With");

    private static ClientInfo Client(HttpContext http) =>
        new(http.Connection.RemoteIpAddress?.ToString(), http.Request.Headers.UserAgent.ToString());

    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);

    private static Guid? SignedInUserId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : null;

    private static Guid? SessionId(ClaimsPrincipal user) => Guid.TryParse(user.FindFirstValue(SmartProcureClaims.SessionId), out var sid) ? sid : null;

    private static IResult Problem(int status, string code, string title) =>
        Results.Problem(new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } });
}
