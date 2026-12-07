using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();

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

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection(); // local dev runs on plain http://localhost:5080
}

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>(); // after authentication, before authorization
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SmartProcure API v1");
        options.RoutePrefix = "swagger"; // http://localhost:5080/swagger
    });
    app.MapDevTokenEndpoint(); // issues test tokens; never mapped outside Development
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapBranchEndpoints();

app.Run();

public partial class Program { } // for WebApplicationFactory in tests