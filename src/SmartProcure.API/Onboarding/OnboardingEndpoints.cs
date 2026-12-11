using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SmartProcure.API.Authorization;
using SmartProcure.Application.Abstractions;
using P = SmartProcure.Domain.Platform.PlatformCatalog.Permissions;

namespace SmartProcure.API.Onboarding;

/// <summary>
/// The setup wizard (Phase 3 spec section 4). PUT /onboarding/{step} takes that step's body; ?skip=true marks steps
/// 2 to 5 as done without changes (step 1 cannot be skipped).
/// </summary>
public static class OnboardingEndpoints
{
    public static IEndpointRouteBuilder MapOnboardingEndpoints(this IEndpointRouteBuilder app)
    {
        var onboarding = app.MapGroup("/api/v1/onboarding").WithTags("Onboarding");

        onboarding.MapGet("/", async (IOnboardingService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)))
            .RequirePermission(P.OrganizationSettingsManage);

        onboarding.MapPut("/{step:int}", async (int step, bool? skip, HttpRequest request, IOnboardingService service,
            IOptions<JsonOptions> json, CancellationToken ct) =>
        {
            var options = json.Value.SerializerOptions;
            try
            {
                if (skip == true || step == 5)
                {
                    await service.CompleteStepAsync(step, ct); // step 5's invitations go through /members/invitations
                    return Results.NoContent();
                }
                switch (step)
                {
                    case 1: await service.SaveProfileAsync(await BodyAsync<OnboardingProfile>(request, options, ct), ct); break;
                    case 2: await service.SaveRegionAsync(await BodyAsync<OnboardingRegion>(request, options, ct), ct); break;
                    case 3: await service.SavePlacesAsync(await BodyAsync<OnboardingPlaces>(request, options, ct), ct); break;
                    case 4: await service.SaveModulesAsync(await BodyAsync<OnboardingModules>(request, options, ct), ct); break;
                    default: return Results.NotFound();
                }
                return Results.NoContent();
            }
            catch (JsonException)
            {
                return Results.Problem(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "The request body does not match this step.",
                    Extensions = { ["code"] = "onboarding.body" },
                });
            }
        }).RequirePermission(P.OrganizationSettingsManage);

        return app;
    }

    private static async Task<T> BodyAsync<T>(HttpRequest request, JsonSerializerOptions options, CancellationToken ct) =>
        await JsonSerializer.DeserializeAsync<T>(request.Body, options, ct) ?? throw new JsonException("Empty body.");
}
