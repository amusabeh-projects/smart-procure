using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Platform;

namespace SmartProcure.Domain.Tests;

public class PlatformCatalogTests
{
    [Fact]
    public void Every_permission_belongs_to_a_known_module_and_is_unique()
    {
        var modules = PlatformCatalog.AllModules.Select(m => m.Code).ToHashSet();
        Assert.All(PlatformCatalog.AllPermissions, code => Assert.Contains(new PermissionDefinition(code, false).ModuleCode, modules));
        Assert.Equal(PlatformCatalog.AllPermissions.Count, PlatformCatalog.AllPermissions.Distinct().Count());
        Assert.Contains("Procurement.Request.Approve", PlatformCatalog.AllPermissions);
    }

    [Fact]
    public void Plans_only_use_known_modules_and_include_the_core_ones()
    {
        var modules = PlatformCatalog.AllModules.ToDictionary(m => m.Code);
        foreach (var plan in PlatformCatalog.AllPlans)
        {
            Assert.All(plan.ModuleCodes, m => Assert.True(modules.ContainsKey(m), $"{plan.Code}: unknown module {m}"));
            Assert.All(modules.Values.Where(m => m.IsCore && m.Code != PlatformCatalog.Modules.Platform),
                core => Assert.Contains(core.Code, plan.ModuleCodes));
            Assert.DoesNotContain(PlatformCatalog.Modules.Platform, plan.ModuleCodes);
        }
    }

    [Theory]
    [InlineData("Procurement.Request")]
    [InlineData("Procurement..Approve")]
    [InlineData("A.B.C.D")]
    public void Permission_codes_are_module_resource_action(string code) =>
        Assert.Throws<DomainException>(() => new PermissionDefinition(code, false));

    [Fact]
    public void Published_templates_are_frozen()
    {
        var template = new IndustryTemplate(Guid.NewGuid(), 1, """{"categories":[]}""");
        template.Edit("""{"categories":["Food"]}""");
        template.Publish(DateTime.UtcNow);
        Assert.Throws<DomainException>(() => template.Edit("{}"));
        Assert.Throws<DomainException>(() => template.Publish(DateTime.UtcNow));
    }
}

public class TokenTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Tokens_are_random_and_stored_as_sha256()
    {
        var a = TokenHash.NewToken();
        Assert.NotEqual(a, TokenHash.NewToken());
        Assert.Equal(32, TokenHash.Of(a).Length);
        Assert.Equal(TokenHash.Of(a), TokenHash.Of(a));
    }

    [Fact]
    public void A_refresh_token_rotates_once()
    {
        var token = new RefreshToken(Guid.NewGuid(), null, Guid.NewGuid(), TokenHash.Of("a"), Now, Now.AddDays(1));
        var next = token.Rotate(TokenHash.Of("b"), Now.AddHours(1), Now.AddDays(2));

        Assert.Equal(token.FamilyId, next.FamilyId);
        Assert.Equal(next.Id, token.ReplacedById);
        Assert.False(token.IsActive(Now.AddHours(1)));
        Assert.Throws<DomainException>(() => token.Rotate(TokenHash.Of("c"), Now.AddHours(2), Now.AddDays(2))); // reuse
    }

    [Fact]
    public void Verification_tokens_are_single_use_purpose_bound_and_expire()
    {
        var token = new VerificationToken(Guid.NewGuid(), VerificationPurpose.PasswordReset, TokenHash.Of("x"), Now, Now.AddHours(1));
        Assert.Throws<DomainException>(() => token.Use(VerificationPurpose.EmailConfirm, Now));
        Assert.Throws<DomainException>(() => token.Use(VerificationPurpose.PasswordReset, Now.AddHours(2)));
        token.Use(VerificationPurpose.PasswordReset, Now.AddMinutes(5));
        Assert.Throws<DomainException>(() => token.Use(VerificationPurpose.PasswordReset, Now.AddMinutes(6)));
    }
}

public class DocumentNumberFormatTests
{
    [Theory]
    [InlineData("{PREFIX}-{YYYY}-{00000}", 42, "PO-2026-00042")]
    [InlineData("{PREFIX}/{YY}{MM}/{000}", 7, "PO/2603/007")]
    [InlineData("{PREFIX}-{00}", 123, "PO-123")] // never truncated
    public void Numbers_follow_the_pattern(string pattern, long value, string expected) =>
        Assert.Equal(expected, SmartProcure.Domain.Processes.DocumentSequence.FormatNumber("PO", pattern, value, new DateOnly(2026, 3, 1)));
}

public class SignInRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Five_failures_lock_for_fifteen_minutes_and_a_sign_in_clears_the_count()
    {
        var account = new UserAccount("a@example.com", "hash", "en");
        for (var i = 0; i < 4; i++) account.RecordFailedSignIn(Now);
        Assert.False(account.IsLockedOut(Now));

        account.RecordFailedSignIn(Now);
        Assert.True(account.IsLockedOut(Now.AddMinutes(14)));
        Assert.False(account.IsLockedOut(Now.AddMinutes(15)));

        account.RecordFailedSignIn(Now.AddMinutes(20));
        account.RecordSignIn(Now.AddMinutes(21));
        Assert.Equal(0, account.FailedCount);
        Assert.Equal(Now.AddMinutes(21), account.LastSignInAt);
    }

    [Fact]
    public void A_session_never_outlives_its_absolute_limit()
    {
        var first = RefreshToken.StartFamily(Guid.NewGuid(), null, TokenHash.Of("a"), Now, "10.0.0.1", "test");
        Assert.Equal(Now.AddDays(14), first.ExpiresAt);
        Assert.Equal(Now.AddDays(90), first.AbsoluteExpiresAt);

        var late = first.Rotate(TokenHash.Of("b"), Now.AddDays(13), Now.AddDays(27));
        var last = late.Rotate(TokenHash.Of("c"), Now.AddDays(26), Now.AddDays(120)); // asks past day 90
        Assert.Equal(Now.AddDays(90), last.ExpiresAt); // capped
        Assert.Equal(first.FamilyId, last.FamilyId);
    }

    [Fact]
    public void Invited_accounts_have_no_password_yet() =>
        Assert.False(new UserAccount("invited@example.com", null, "ar").HasPassword);
}
