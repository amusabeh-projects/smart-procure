using SmartProcure.API.Authorization;
using SmartProcure.Application.Messaging;
using SmartProcure.Application.Organizations;
using SmartProcure.Domain.Platform;

namespace SmartProcure.API.Endpoints;

public static class BranchEndpoints
{
    public sealed record RenameBranchRequest(string NameEn, string? NameAr);

    public static IEndpointRouteBuilder MapBranchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/branches").WithTags("Branches");

        group.MapGet("/", async (IDispatcher dispatcher, HttpContext http, CancellationToken ct) =>
        {
            var language = http.Request.Headers.AcceptLanguage.ToString().StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
            return Results.Ok(await dispatcher.QueryAsync(new ListBranchesQuery(language), ct));
        }).RequirePermission(PlatformCatalog.Permissions.OrganizationBranchView);

        group.MapPost("/", async (CreateBranchCommand command, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var id = await dispatcher.SendAsync(command, ct);
            return Results.Created($"/api/v1/branches/{id}", new { id });
        }).RequirePermission(PlatformCatalog.Permissions.OrganizationBranchManage);

        group.MapPatch("/{id:guid}", async (Guid id, RenameBranchRequest request, IDispatcher dispatcher, CancellationToken ct) =>
            await dispatcher.SendAsync(new RenameBranchCommand(id, request.NameEn, request.NameAr), ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(PlatformCatalog.Permissions.OrganizationBranchManage);
        return app;
    }
}
