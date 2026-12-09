using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SmartProcure.API.Tenancy;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.API.Auth;

/// <summary>
/// Issues the 15-minute access token (Phase 3 spec, section 1): sub, tid, mid, pv, sid, amr.
/// HS256 with the configured key today; RS256 from Key Vault later without changing the claims.
/// </summary>
public sealed class JwtAccessTokenIssuer(IConfiguration configuration, IClock clock) : IAccessTokenIssuer
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);
    public const string KeyId = "k1";

    private readonly JsonWebTokenHandler _handler = new();

    public IssuedAccessToken Issue(AccessTokenRequest request)
    {
        var jwt = configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!)) { KeyId = KeyId };

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, request.UserAccountId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(SmartProcureClaims.SessionId, request.SessionId.ToString()),
            new(SmartProcureClaims.AuthMethods, "pwd"),
        };
        if (request.MfaUsed) claims.Add(new Claim(SmartProcureClaims.AuthMethods, "mfa"));
        if (request.TenantId is { } tid) claims.Add(new Claim(SmartProcureClaims.TenantId, tid.ToString()));
        if (request.MembershipId is { } mid) claims.Add(new Claim(SmartProcureClaims.MembershipId, mid.ToString()));
        if (request.PermissionsVersion is { } pv) claims.Add(new Claim(SmartProcureClaims.PermissionsVersion, pv.ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer32));

        var now = clock.UtcNow;
        var expires = now + Lifetime;
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt["Issuer"],
            Audience = jwt["Audience"],
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });
        return new IssuedAccessToken(token, expires);
    }
}
