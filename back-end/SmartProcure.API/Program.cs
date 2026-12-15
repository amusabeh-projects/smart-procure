using SmartProcure.API.Helper;
using SmartProcure.API.Middleware;
using Mapster;
using MapsterMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NLog.Extensions.Logging;
using SmartProcure.Application;
using SmartProcure.Infrastructure;
using SmartProcure.Infrastructure.Persistence.DBContext;
using SmartProcure.Shared.Models;
using System.Text.Json.Serialization;
using ConfigurationManager = SmartProcure.Application.Shared.ConfigurationManager;
using SmartProcure.Application.Interfaces.Security;
using SmartProcure.Application.Services.Security;
using SmartProcure.Domain.Entities;

var builder = WebApplication.CreateBuilder(args);

var env = builder.Environment.EnvironmentName;

builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{env}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services
    .AddControllers(options =>
    {
        options.Conventions.Add(
            new Microsoft.AspNetCore.Mvc.ApplicationModels.RouteTokenTransformerConvention(
                new KebabCaseParameterTransformer()
            )
        );
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>();

if (string.IsNullOrEmpty(jwtSettings?.Secret) || jwtSettings.Secret.Length < 32)
    throw new InvalidOperationException("Jwt:Secret is missing or shorter than 32 characters. Set it in appsettings.Development.json or with: dotnet user-secrets set \"Jwt:Secret\" \"<64 random characters>\" --project SmartProcure.API");

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

builder.Services.AddJwtAuthentication(jwtSettings!);

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("Email"));

// Protects the owners' authenticator secrets at rest.
builder.Services.AddDataProtection();

builder.Services.AddAuthorization();
ConfigureLogging(builder.Logging.ClearProviders());

TypeAdapterConfig.GlobalSettings.Scan(typeof(Program).Assembly);

builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
builder.Services.AddScoped<IMapper, ServiceMapper>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IPasswordService, PasswordService>();

ConfigurationManager.Initialize(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseErrorHandler();
app.UseRouting();
app.UseCors("AllowAll");
app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// The database is created and seeded on first run, in every environment.
using (var scope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();

void ConfigureLogging(ILoggingBuilder loggingBuilder)
{
    loggingBuilder.ClearProviders();
    loggingBuilder.AddNLog();
}
