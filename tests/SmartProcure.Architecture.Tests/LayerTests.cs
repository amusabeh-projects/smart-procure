using System.Reflection;
using NetArchTest.Rules;
using SmartProcure.Domain.Common;

namespace SmartProcure.Architecture.Tests;

public class LayerTests
{
    private static readonly Assembly Domain = typeof(Entity).Assembly;
    private static readonly Assembly Application = typeof(SmartProcure.Application.DependencyInjection).Assembly;
    private static readonly Assembly Persistence = typeof(SmartProcure.Persistence.AppDbContext).Assembly;

    [Fact]
    public void Domain_depends_on_nothing_else()
    {
        var result = Types.InAssembly(Domain).ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "SmartProcure.Application", "SmartProcure.Persistence",
                "SmartProcure.Infrastructure", "SmartProcure.API", "Microsoft.AspNetCore")
            .GetResult();
        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Application_does_not_depend_on_outer_layers()
    {
        var result = Types.InAssembly(Application).ShouldNot()
            .HaveDependencyOnAny("SmartProcure.Persistence", "SmartProcure.Infrastructure", "SmartProcure.API", "Microsoft.AspNetCore")
            .GetResult();
        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Persistence_does_not_depend_on_api_or_infrastructure()
    {
        var result = Types.InAssembly(Persistence).ShouldNot()
            .HaveDependencyOnAny("SmartProcure.API", "SmartProcure.Infrastructure")
            .GetResult();
        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Tenant_entities_do_not_expose_a_public_TenantId_setter()
    {
        var offenders = Domain.GetTypes()
            .Where(t => typeof(ITenantOwned).IsAssignableFrom(t) && !t.IsInterface)
            .Where(t => t.GetProperty(nameof(ITenantOwned.TenantId))?.SetMethod?.IsPublic == true)
            .Select(t => t.Name)
            .ToList();
        Assert.Empty(offenders);
    }

    private static string Describe(TestResult result) =>
        result.IsSuccessful ? "" : "Violations: " + string.Join(", ", result.FailingTypeNames ?? []);
}
