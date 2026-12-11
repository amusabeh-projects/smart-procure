using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using SmartProcure.API.Authorization;
using SmartProcure.API.Me;
using SmartProcure.API.Members;
using SmartProcure.API.Onboarding;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using SmartProcure.API.Auth;
using SmartProcure.API.Endpoints;
using SmartProcure.API.Errors;
using SmartProcure.API.OpenApi;
using SmartProcure.API.Tenancy;
using SmartProcure.Application;
using SmartProcure.Application.Abstractions;
using SmartProcure.Infrastructure;
using SmartProcure.Persistence;
using SmartProcure.Persistence.Platform;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddPersistence(builder.Configuration);

builder.Services.AddHttpContextAccessor();
// Enums as names in responses ("Invited", "Branch"); requests may send names or numbers.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

var jwt = builder.Configuration.GetSection("Jwt");
var signingKey = jwt["SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:SigningKey is missing or shorter than 32 characters. Locally run: " +
        "dotnet user-secrets set \"Jwt:SigningKey\" \"$(openssl rand -base64 48)\" --project src/SmartProcure.API " +
        "(user-secrets are only loaded in Development).");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep "sub", "tid", "mid" as issued
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)) { KeyId = JwtAccessTokenIssuer.KeyId },
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
// Fail closed: an endpoint that declares no access level still needs a signed-in user (and the architecture test fails).
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddScoped<IAuthorizationHandler, AccessAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemAuthorizationResultHandler>();
builder.Services.AddScoped<CurrentAccess>();
builder.Services.AddScoped<ICurrentAccess>(sp => sp.GetRequiredService<CurrentAccess>());
builder.Services.AddScoped<IDataScope>(sp => sp.GetRequiredService<CurrentAccess>());
builder.Services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

// Per-IP limits on the anonymous auth endpoints (Phase 3 spec, section 8); 429 with Retry-After.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, _) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        return ValueTask.CompletedTask;
    };
    options.AddPolicy(AuthEndpoints.SignInPolicy, http => PerIpPerMinute(http, builder.Configuration.GetValue("Auth:SignInPerMinute", 10)));
    // The sign-up form checks the web address as the person types: its own, more generous budget than sign-in.
    options.AddPolicy(AuthEndpoints.LookupPolicy, http => PerIpPerMinute(http, builder.Configuration.GetValue("Auth:LookupPerMinute", 30)));
    options.AddPolicy(AuthEndpoints.RefreshPolicy, http => PerIpPerMinute(http, builder.Configuration.GetValue("Auth:RefreshPerMinute", 60)));
    options.AddPolicy(AuthEndpoints.RegisterPolicy, http => RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Auth:RegisterPerHour", 5), Window = TimeSpan.FromHours(1), QueueLimit = 0 }));
    options.AddPolicy(AuthEndpoints.EmailPolicy, http => RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Auth:EmailPerHour", 3), Window = TimeSpan.FromHours(1), QueueLimit = 0 }));
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

// Platform catalog (modules, permissions, plans, industries) from code constants; adds only what is missing.
if (app.Configuration.GetValue("Seed:PlatformCatalog", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    var seeded = await scope.ServiceProvider.GetRequiredService<PlatformCatalogSeeder>().SeedAsync();
    if (seeded.Total > 0)
    {
        app.Logger.LogInformation("Platform catalog seeded: {Result}", seeded);
    }
}

// Request logging outside the exception handler, so it logs the status actually sent (422 for a rule, not 500).
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection(); // local dev runs on plain http://localhost:5080
}

if (app.Environment.IsDevelopment())
{
    // Static Swagger UI files, served before authorization (the fallback policy would otherwise ask for a token).
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SmartProcure API v1");
        options.RoutePrefix = "swagger"; // http://localhost:5080/swagger
    });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>(); // after authentication, before authorization
app.UseAuthorization();

// /openapi/v1.json: Swagger UI in Development; the API isolation suite generates its requests from it in Testing.
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapAuthEndpoints();
app.MapBranchEndpoints();
app.MapMeEndpoints();
app.MapMemberEndpoints();
app.MapOnboardingEndpoints();

app.Run();

static RateLimitPartition<string> PerIpPerMinute(HttpContext http, int limit) =>
    RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });

public partial class Program { } // for WebApplicationFactory in tests