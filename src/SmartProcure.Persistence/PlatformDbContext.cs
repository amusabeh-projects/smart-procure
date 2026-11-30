using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Platform;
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
    }
}
