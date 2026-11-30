using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SmartProcure.API.Tenancy;
using SmartProcure.Application.Messaging;
using SmartProcure.Application.Organizations;

namespace SmartProcure.API.Endpoints;

public static class BranchEndpoints
{
    public static IEndpointRouteBuilder MapBranchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/branches").RequireAuthorization();

        group.MapGet("/", async (IDispatcher dispatcher, HttpContext http, CancellationToken ct) =>
        {
            var language = http.Request.Headers.AcceptLanguage.ToString().StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
            return Results.Ok(await dispatcher.QueryAsync(new ListBranchesQuery(language), ct));
        });

        group.MapPost("/", async (CreateBranchCommand command, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var id = await dispatcher.SendAsync(command, ct);
            return Results.Created($"/api/v1/branches/{id}", new { id });
        });

        // Permission policies (Organization.Branch.Create etc.) are added in Phase 4.
        return app;
    }
}

public static class DevTokenEndpoint
{
    public sealed record DevTokenRequest(Guid UserAccountId, Guid TenantId, Guid? MembershipId);

    /// <summary>Development only: issues a short-lived token so the tenancy path can be exercised before Phase 3 auth.</summary>
    public static IEndpointRouteBuilder MapDevTokenEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/dev/token", (DevTokenRequest request, IConfiguration configuration) =>
        {
            var jwt = configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, request.UserAccountId.ToString()),
                new(SmartProcureClaims.TenantId, request.TenantId.ToString()),
            };
            if (request.MembershipId is { } mid) claims.Add(new Claim(SmartProcureClaims.MembershipId, mid.ToString()));

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = jwt["Issuer"],
                Audience = jwt["Audience"],
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(15),
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
            };

            return Results.Ok(new { accessToken = new JsonWebTokenHandler().CreateToken(descriptor) });
        }).AllowAnonymous();
        return app;
    }
}
