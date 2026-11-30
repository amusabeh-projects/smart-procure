using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;
using SmartProcure.Persistence;
using SmartProcure.Persistence.Security;

namespace SmartProcure.Isolation.Tests;

/// <summary>
/// Keeps tenant-security.sql in step with the EF model. Needs no database. When a tenant table or
/// tenant FK is added, this fails and rewrites the script; commit it and add a migration that calls
/// migrationBuilder.ApplyTenantSecurity().
/// </summary>
public sealed class SecurityScriptTests
{
    [Fact]
    public void Embedded_security_script_matches_the_model()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused;TrustServerCertificate=True")
            .Options;
        using var context = new AppDbContext(options, new NoTenant());

        var generated = TenantSecurityScriptGenerator.Generate(context);
        var embedded = TenantSecurityScriptGenerator.LoadEmbeddedScript();

        var expected = TenantSecurityScriptGenerator.SplitBatches(generated).Order(StringComparer.Ordinal).ToList();
        var actual = TenantSecurityScriptGenerator.SplitBatches(embedded).Order(StringComparer.Ordinal).ToList();

        if (!expected.SequenceEqual(actual))
        {
            var path = FindSourcePath();
            if (path is not null) File.WriteAllText(path, generated);
            Assert.Fail(
                $"tenant-security.sql was out of date and has been regenerated at {path ?? "(source not found)"}. " +
                "Commit it and add a migration calling ApplyTenantSecurity(). Generated script:\n" + generated);
        }
    }

    private static string? FindSourcePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SmartProcure.slnx"))) dir = dir.Parent;
        return dir is null ? null : Path.Combine(dir.FullName, "src", "SmartProcure.Persistence", "Security", "tenant-security.sql");
    }

    private sealed class NoTenant : SmartProcure.Application.Abstractions.ITenantContext
    {
        public Guid? TenantId => null;
        public TenantState? State => null;
        public bool IsPlatformScope => true;
    }
}
