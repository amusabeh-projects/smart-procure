using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

/// <summary>Marker for the tenant-side configuration namespace.</summary>
public static class OrganizationConfigurations { }

// Foreign keys below are single-column for EF navigation. The composite (TenantId, XId) -> (TenantId, Id)
// constraints are added by tenant-security.sql (TenantSecurityScriptGenerator) for every tenant-to-tenant FK.

internal sealed class OrganizationConfig : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> b)
    {
        b.ToTable("Organizations", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.LegalName).HasMaxLength(300);
        b.Property(x => x.TaxNumber).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.CountryCode).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        b.Property(x => x.BaseCurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_Organizations_TenantId");
        b.HasJsonCheck("Organizations", nameof(Organization.Name));
    }
}

internal sealed class OrganizationSettingConfig : IEntityTypeConfiguration<OrganizationSetting>
{
    public void Configure(EntityTypeBuilder<OrganizationSetting> b)
    {
        b.ToTable("OrganizationSettings", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Key).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.ValueJson).HasColumnName("Value").IsJson();
        b.HasIndex(x => new { x.TenantId, x.Key }).IsUnique().HasDatabaseName("UX_OrganizationSettings_TenantId_Key");
        b.HasJsonCheck("OrganizationSettings", "Value");
    }
}

internal sealed class TenantModuleConfig : IEntityTypeConfiguration<TenantModule>
{
    public void Configure(EntityTypeBuilder<TenantModule> b)
    {
        b.ToTable("TenantModules", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ModuleCode).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.ModuleCode }).IsUnique().HasDatabaseName("UX_TenantModules_TenantId_ModuleCode");
    }
}

internal sealed class BranchConfig : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> b)
    {
        b.ToTable("Branches", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.AddressJson).HasColumnName("Address").IsJson();
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_Branches_TenantId_Code");
        b.HasJsonCheck("Branches", nameof(Branch.Name), "Address");
    }
}

internal sealed class DepartmentConfig : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("Departments", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_Departments_TenantId_Code");
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.ParentDepartmentId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.HeadUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("Departments", nameof(Department.Name));
    }
}

internal sealed class CostCenterConfig : IEntityTypeConfiguration<CostCenter>
{
    public void Configure(EntityTypeBuilder<CostCenter> b)
    {
        b.ToTable("CostCenters", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_CostCenters_TenantId_Code");
        b.HasJsonCheck("CostCenters", nameof(CostCenter.Name));
    }
}

internal sealed class WarehouseConfig : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> b)
    {
        b.ToTable("Warehouses", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_Warehouses_TenantId_Code");
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("Warehouses", nameof(Warehouse.Name));
    }
}

internal sealed class WarehouseLocationConfig : IEntityTypeConfiguration<WarehouseLocation>
{
    public void Configure(EntityTypeBuilder<WarehouseLocation> b)
    {
        b.ToTable("WarehouseLocations", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.WarehouseId, x.Code }).IsUnique().HasDatabaseName("UX_WarehouseLocations_TenantId_WarehouseId_Code");
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class OrganizationUserConfig : IEntityTypeConfiguration<OrganizationUser>
{
    public void Configure(EntityTypeBuilder<OrganizationUser> b)
    {
        b.ToTable("OrganizationUsers", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.JobTitle).HasMaxLength(150);
        // UserAccountId -> identity.UserAccounts is a cross-context FK, added by tenant-security.sql.
        b.HasIndex(x => new { x.TenantId, x.UserAccountId }).IsUnique().HasDatabaseName("UX_OrganizationUsers_TenantId_UserAccountId");
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.DefaultBranchId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<OrganizationUser, MemberStatus>("OrganizationUsers", nameof(OrganizationUser.Status));
    }
}

internal sealed class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Roles", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_Roles_TenantId_Code");
        b.HasMany(x => x.Permissions).WithOne().HasForeignKey(p => p.RoleId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Permissions).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasJsonCheck("Roles", nameof(Role.Name));
    }
}

internal sealed class RolePermissionConfig : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("RolePermissions", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.PermissionCode).HasMaxLength(150).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.RoleId, x.PermissionCode }).IsUnique().HasDatabaseName("UX_RolePermissions_TenantId_RoleId_PermissionCode");
    }
}

internal sealed class UserRoleAssignmentConfig : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> b)
    {
        b.ToTable("UserRoleAssignments", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.TenantId, x.OrganizationUserId, x.RoleId, x.ScopeType, x.ScopeId })
            .IsUnique().HasDatabaseName("UX_UserRoleAssignments_Scope");
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.OrganizationUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<UserRoleAssignment, ScopeType>("UserRoleAssignments", nameof(UserRoleAssignment.ScopeType));
        b.ToTable(t => t.HasCheckConstraint(
            "CK_UserRoleAssignments_ScopeId",
            "([ScopeType] IN (1, 5) AND [ScopeId] IS NULL) OR ([ScopeType] IN (2, 3, 4) AND [ScopeId] IS NOT NULL)"));
    }
}

internal sealed class ApprovalDelegationConfig : IEntityTypeConfiguration<ApprovalDelegation>
{
    public void Configure(EntityTypeBuilder<ApprovalDelegation> b)
    {
        b.ToTable("ApprovalDelegations", Schemas.Org);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Reason).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.ToUserId, x.StartsAt, x.EndsAt }).HasDatabaseName("IX_ApprovalDelegations_ToUser_Period");
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.FromUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.ToUserId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ApprovalDelegations_Period", "[EndsAt] > [StartsAt]");
            t.HasCheckConstraint("CK_ApprovalDelegations_NotSelf", "[FromUserId] <> [ToUserId]");
        });
    }
}
