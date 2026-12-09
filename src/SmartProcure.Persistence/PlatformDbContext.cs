using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Platform;
using SmartProcure.Domain.Reference;
using SmartProcure.Persistence.Configurations.Platform;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence;

/// <summary>
/// Platform-side context (platform, identity, ref schemas). Connects as the app_platform principal.
/// Has its own migration history and is migrated before AppDbContext, because tenant tables
/// reference platform.Tenants.
/// </summary>
public sealed class PlatformDbContext(DbContextOptions<PlatformDbContext> options) : DbContext(options)
{
    public const string MigrationsHistoryTable = "__PlatformMigrationsHistory";

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<PlanLimit> PlanLimits => Set<PlanLimit>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<PlanFeature> PlanFeatures => Set<PlanFeature>();
    public DbSet<Industry> Industries => Set<Industry>();
    public DbSet<IndustryTemplate> IndustryTemplates => Set<IndustryTemplate>();
    public DbSet<ModuleDefinition> ModuleDefinitions => Set<ModuleDefinition>();
    public DbSet<PermissionDefinition> PermissionDefinitions => Set<PermissionDefinition>();
    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<VerificationToken> VerificationTokens => Set<VerificationToken>();
    public DbSet<SupplierAccount> SupplierAccounts => Set<SupplierAccount>();
    public DbSet<MfaRecoveryCode> MfaRecoveryCodes => Set<MfaRecoveryCode>();
    public DbSet<SignInEvent> SignInEvents => Set<SignInEvent>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<SystemUnit> SystemUnits => Set<SystemUnit>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        SharedConventions.Apply(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(ConfigureTenant);
        modelBuilder.Entity<SubscriptionPlan>(ConfigurePlan);
        modelBuilder.Entity<PlanLimit>(ConfigurePlanLimit);
        modelBuilder.Entity<Subscription>(ConfigureSubscription);
        modelBuilder.Entity<UserAccount>(ConfigureUserAccount);
        modelBuilder.Entity<PlanFeature>(ConfigurePlanFeature);
        modelBuilder.Entity<Industry>(ConfigureIndustry);
        modelBuilder.Entity<IndustryTemplate>(ConfigureIndustryTemplate);
        modelBuilder.Entity<ModuleDefinition>(ConfigureModule);
        modelBuilder.Entity<PermissionDefinition>(ConfigurePermission);
        modelBuilder.Entity<PlatformUser>(ConfigurePlatformUser);
        modelBuilder.Entity<RefreshToken>(ConfigureRefreshToken);
        modelBuilder.Entity<VerificationToken>(ConfigureVerificationToken);
        modelBuilder.Entity<SupplierAccount>(ConfigureSupplierAccount);
        modelBuilder.Entity<MfaRecoveryCode>(ConfigureMfaRecoveryCode);
        modelBuilder.Entity<SignInEvent>(ConfigureSignInEvent);
        modelBuilder.Entity<Currency>(ConfigureCurrency);
        modelBuilder.Entity<Country>(ConfigureCountry);
        modelBuilder.Entity<Language>(ConfigureLanguage);
        modelBuilder.Entity<SystemUnit>(ConfigureSystemUnit);
    }

    private static void ConfigureTenant(EntityTypeBuilder<Tenant> b)
    {
        b.ToTable("Tenants", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Slug).HasMaxLength(63).IsUnicode(false);
        b.Property(x => x.BaseCurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.DefaultLanguage).HasMaxLength(10).IsUnicode(false);
        b.Property(x => x.TimeZone).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.ConnectionKey).HasMaxLength(200).IsUnicode(false);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("UX_Tenants_Slug");
        b.HasIndex(x => x.State).HasDatabaseName("IX_Tenants_State");
        b.HasEnumCheck<Tenant, TenantState>("Tenants", nameof(Tenant.State));
        b.HasEnumCheck<Tenant, DeploymentMode>("Tenants", nameof(Tenant.DeploymentMode));
        b.HasOne<Industry>().WithMany().HasForeignKey(x => x.IndustryId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Currency>().WithMany().HasForeignKey(x => x.BaseCurrencyCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Language>().WithMany().HasForeignKey(x => x.DefaultLanguage).OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigurePlan(EntityTypeBuilder<SubscriptionPlan> b)
    {
        b.ToTable("SubscriptionPlans", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.PriceMonthly).HasPrecision(19, 4);
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_SubscriptionPlans_Code");
    }

    private static void ConfigurePlanLimit(EntityTypeBuilder<PlanLimit> b)
    {
        b.ToTable("PlanLimits", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.LimitKey).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => new { x.PlanId, x.LimitKey }).IsUnique().HasDatabaseName("UX_PlanLimits_PlanId_LimitKey");
        b.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigureSubscription(EntityTypeBuilder<Subscription> b)
    {
        b.ToTable("Subscriptions", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.TenantId).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_Subscriptions_TenantId_Current");
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigureUserAccount(EntityTypeBuilder<UserAccount> b)
    {
        b.ToTable("UserAccounts", Schemas.Identity);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.NormalizedEmail).HasMaxLength(256);
        b.Property(x => x.PasswordHash).HasMaxLength(500).IsUnicode(false);
        b.Property(x => x.MfaSecretProtected).HasMaxLength(500).IsUnicode(false);
        b.Property(x => x.PreferredLanguage).HasMaxLength(10).IsUnicode(false);
        b.Property(x => x.SecurityStamp).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.NormalizedEmail).IsUnique().HasDatabaseName("UX_UserAccounts_NormalizedEmail");
        b.HasOne<Language>().WithMany().HasForeignKey(x => x.PreferredLanguage).OnDelete(DeleteBehavior.NoAction);
    }

    // ---------------------------------------------------------------- platform catalog

    private static void ConfigureModule(EntityTypeBuilder<ModuleDefinition> b)
    {
        b.ToTable("ModuleDefinitions", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
        b.HasAlternateKey(x => x.Code).HasName("UX_ModuleDefinitions_Code"); // referenced by permissions and plan features
        b.HasJsonCheck("ModuleDefinitions", nameof(ModuleDefinition.Name));
    }

    private static void ConfigurePermission(EntityTypeBuilder<PermissionDefinition> b)
    {
        b.ToTable("PermissionDefinitions", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.ModuleCode).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_PermissionDefinitions_Code");
        b.HasOne<ModuleDefinition>().WithMany().HasForeignKey(x => x.ModuleCode).HasPrincipalKey(m => m.Code).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_PermissionDefinitions_Code", "[Code] LIKE [ModuleCode] + '.%.%'"));
    }

    private static void ConfigurePlanFeature(EntityTypeBuilder<PlanFeature> b)
    {
        b.ToTable("PlanFeatures", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ModuleCode).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.FeatureCode).HasMaxLength(100).IsUnicode(false);
        b.HasIndex(x => new { x.PlanId, x.ModuleCode, x.FeatureCode }).IsUnique().HasDatabaseName("UX_PlanFeatures_PlanId_ModuleCode_FeatureCode");
        b.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ModuleDefinition>().WithMany().HasForeignKey(x => x.ModuleCode).HasPrincipalKey(m => m.Code).OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigureIndustry(EntityTypeBuilder<Industry> b)
    {
        b.ToTable("Industries", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_Industries_Code");
        b.HasJsonCheck("Industries", nameof(Industry.Name));
    }

    private static void ConfigureIndustryTemplate(EntityTypeBuilder<IndustryTemplate> b)
    {
        b.ToTable("IndustryTemplates", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Payload).IsJson();
        b.Ignore(x => x.IsPublished);
        b.HasIndex(x => new { x.IndustryId, x.Version }).IsUnique().HasDatabaseName("UX_IndustryTemplates_IndustryId_Version");
        b.HasOne<Industry>().WithMany().HasForeignKey(x => x.IndustryId).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("IndustryTemplates", nameof(IndustryTemplate.Payload));
        b.ToTable(t => t.HasCheckConstraint("CK_IndustryTemplates_Version", "[Version] >= 1"));
    }

    private static void ConfigurePlatformUser(EntityTypeBuilder<PlatformUser> b)
    {
        b.ToTable("PlatformUsers", Schemas.Platform);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.UserAccountId).IsUnique().HasDatabaseName("UX_PlatformUsers_UserAccountId");
        b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<PlatformUser, PlatformRole>("PlatformUsers", nameof(PlatformUser.Role));
    }

    // ---------------------------------------------------------------- identity

    private static void ConfigureRefreshToken(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("RefreshTokens", Schemas.Identity);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TokenHash).HasColumnType("binary(32)");
        b.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("UX_RefreshTokens_TokenHash");
        b.HasIndex(x => new { x.UserAccountId, x.FamilyId }).HasDatabaseName("IX_RefreshTokens_UserAccountId_FamilyId");
        b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<RefreshToken>().WithMany().HasForeignKey(x => x.ReplacedById).OnDelete(DeleteBehavior.NoAction);
        b.Property(x => x.IpAddress).HasMaxLength(45).IsUnicode(false);
        b.Property(x => x.UserAgent).HasMaxLength(300);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_RefreshTokens_Expiry", "[ExpiresAt] > [CreatedAt]");
            t.HasCheckConstraint("CK_RefreshTokens_Absolute", "[ExpiresAt] <= [AbsoluteExpiresAt]");
        });
    }

    private static void ConfigureMfaRecoveryCode(EntityTypeBuilder<MfaRecoveryCode> b)
    {
        b.ToTable("MfaRecoveryCodes", Schemas.Identity);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.CodeHash).HasColumnType("binary(32)");
        b.HasIndex(x => new { x.UserAccountId, x.CodeHash }).IsUnique().HasDatabaseName("UX_MfaRecoveryCodes_UserAccountId_CodeHash");
        b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigureSignInEvent(EntityTypeBuilder<SignInEvent> b)
    {
        b.ToTable("SignInEvents", Schemas.Identity);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.NormalizedEmail).HasMaxLength(256);
        b.Property(x => x.IpAddress).HasMaxLength(45).IsUnicode(false);
        b.Property(x => x.UserAgent).HasMaxLength(300);
        b.HasIndex(x => new { x.UserAccountId, x.OccurredAt }).IsDescending(false, true).HasDatabaseName("IX_SignInEvents_UserAccountId_OccurredAt");
        b.HasIndex(x => x.OccurredAt).HasDatabaseName("IX_SignInEvents_OccurredAt"); // the 180-day clean-up
        b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_SignInEvents_FailureReason",
            "([Succeeded] = 1 AND [FailureReason] IS NULL) OR ([Succeeded] = 0 AND [FailureReason] BETWEEN 1 AND 7)"));
    }

    private static void ConfigureVerificationToken(EntityTypeBuilder<VerificationToken> b)
    {
        b.ToTable("VerificationTokens", Schemas.Identity);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TokenHash).HasColumnType("binary(32)");
        b.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("UX_VerificationTokens_TokenHash");
        b.HasIndex(x => new { x.UserAccountId, x.Purpose }).HasDatabaseName("IX_VerificationTokens_UserAccountId_Purpose");
        b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<VerificationToken, VerificationPurpose>("VerificationTokens", nameof(VerificationToken.Purpose));
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_VerificationTokens_Expiry", "[ExpiresAt] > [CreatedAt]"));
    }

    private static void ConfigureSupplierAccount(EntityTypeBuilder<SupplierAccount> b)
    {
        b.ToTable("SupplierAccounts", Schemas.Identity);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.NormalizedEmail).HasMaxLength(256);
        b.Property(x => x.PasswordHash).HasMaxLength(500).IsUnicode(false);
        b.HasIndex(x => x.NormalizedEmail).IsUnique().HasDatabaseName("UX_SupplierAccounts_NormalizedEmail");
    }

    // ---------------------------------------------------------------- reference data (seeded by migrations)

    private static void ConfigureCurrency(EntityTypeBuilder<Currency> b)
    {
        b.ToTable("Currencies", Schemas.Ref);
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.Name).HasMaxLength(100);
        b.ToTable(t => t.HasCheckConstraint("CK_Currencies_MinorUnits", "[MinorUnits] <= 4"));
        b.HasData(ReferenceSeed.Currencies.Select(c => new { c.Code, c.Name, c.MinorUnits }));
    }

    private static void ConfigureCountry(EntityTypeBuilder<Country> b)
    {
        b.ToTable("Countries", Schemas.Ref);
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        b.Property(x => x.DefaultCurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.HasOne<Currency>().WithMany().HasForeignKey(x => x.DefaultCurrencyCode).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("Countries", nameof(Country.Name));
        b.HasData(ReferenceSeed.Countries.Select(c => new { c.Code, Name = ReferenceSeed.Name(c.English, c.Arabic), DefaultCurrencyCode = c.Currency }));
    }

    private static void ConfigureLanguage(EntityTypeBuilder<Language> b)
    {
        b.ToTable("Languages", Schemas.Ref);
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasMaxLength(10).IsUnicode(false);
        b.Property(x => x.Name).HasMaxLength(100);
        b.HasData(ReferenceSeed.Languages.Select(l => new { l.Code, l.Name, l.IsRtl }));
    }

    private static void ConfigureSystemUnit(EntityTypeBuilder<SystemUnit> b)
    {
        b.ToTable("SystemUnits", Schemas.Ref);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_SystemUnits_Code");
        b.HasEnumCheck<SystemUnit, UnitDimension>("SystemUnits", nameof(SystemUnit.Dimension));
        b.HasJsonCheck("SystemUnits", nameof(SystemUnit.Name));
        b.HasData(ReferenceSeed.SystemUnits.Select(u => new { u.Id, u.Code, Name = ReferenceSeed.Name(u.English, u.Arabic), u.Dimension }));
    }
}
