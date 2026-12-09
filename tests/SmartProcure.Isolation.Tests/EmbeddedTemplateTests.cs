using SmartProcure.Domain.Platform;
using SmartProcure.Persistence.Platform;
using SmartProcure.Persistence.Provisioning;

namespace SmartProcure.Isolation.Tests;

// No database: checks the industry templates shipped in the Persistence assembly.
public sealed class EmbeddedTemplateTests
{
    [Fact]
    public void Every_embedded_template_is_valid_and_names_a_known_industry()
    {
        var templates = PlatformCatalogSeeder.EmbeddedTemplates().ToList();
        Assert.Contains(templates, t => t.Industry == "Restaurant" && t.Version == 1);
        Assert.Contains(templates, t => t.Industry == "General" && t.Version == 1); // the fallback for industries without one

        var industries = PlatformCatalog.AllIndustries.Select(i => i.Code).ToHashSet();
        foreach (var (industry, _, json) in templates)
        {
            Assert.Contains(industry, industries);
            TemplatePayload.Parse(json).Validate();
        }
    }

    [Theory]
    [InlineData("*", true)]
    [InlineData("Inventory.*", true)]
    [InlineData("Procurement.Request.Approve", true)]
    [InlineData("Platform.*", false)] // platform permissions are never granted to tenant roles
    [InlineData("Procurement.Request.Fly", false)]
    public void Permission_patterns_expand_against_the_catalog(string pattern, bool matches)
    {
        var expanded = TemplatePayload.ExpandPermission(pattern);
        Assert.Equal(matches, expanded.Count > 0);
        Assert.DoesNotContain(expanded, PlatformCatalog.IsPlatformPermission);
    }
}
