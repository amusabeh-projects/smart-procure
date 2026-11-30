using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Processes;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

// Phase 2 spec, section 4.5 (process schema).
//
// Tables with immutability triggers (tenant-rules.sql) are declared with HasTrigger: EF Core then
// avoids the OUTPUT clause, which SQL Server forbids on tables that have triggers.

internal static class ProcessTriggers
{
    public const string RequestTypeVersions = "TR_RequestTypeVersions_Immutable";
    public const string WorkflowVersions = "TR_WorkflowVersions_Immutable";
    public const string WorkflowStages = "TR_WorkflowStages_Immutable";
    public const string StageApproverRules = "TR_StageApproverRules_Immutable";
    public const string StageConditions = "TR_StageConditions_Immutable";
    public const string CustomFieldDefinitions = "TR_CustomFieldDefinitions_Immutable";
}

internal sealed class RequestTypeBehaviorConverter() : ValueConverter<RequestTypeBehavior, string>(
    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
    v => JsonSerializer.Deserialize<RequestTypeBehavior>(v, (JsonSerializerOptions?)null)!);

internal sealed class RequestTypeBehaviorComparer() : ValueComparer<RequestTypeBehavior>(
    (a, b) => a == b, // records compare by value
    v => v.GetHashCode(),
    v => v); // immutable record: the instance itself is a safe snapshot

internal sealed class WorkflowDefinitionConfig : IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> b)
    {
        b.ToTable("WorkflowDefinitions", Schemas.Process);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_WorkflowDefinitions_TenantId_Code");
        b.HasEnumCheck<WorkflowDefinition, WorkflowAppliesTo>("WorkflowDefinitions", nameof(WorkflowDefinition.AppliesTo));
        b.HasJsonCheck("WorkflowDefinitions", nameof(WorkflowDefinition.Name));
    }
}

internal sealed class WorkflowVersionConfig : IEntityTypeConfiguration<WorkflowVersion>
{
    public void Configure(EntityTypeBuilder<WorkflowVersion> b)
    {
        b.ToTable("WorkflowVersions", Schemas.Process, t => t.HasTrigger(ProcessTriggers.WorkflowVersions));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.TenantId, x.WorkflowDefinitionId, x.VersionNo }).IsUnique()
            .HasDatabaseName("UX_WorkflowVersions_TenantId_WorkflowDefinitionId_VersionNo");
        b.HasOne<WorkflowDefinition>().WithMany().HasForeignKey(x => x.WorkflowDefinitionId).OnDelete(DeleteBehavior.NoAction);
        b.HasMany(x => x.Stages).WithOne().HasForeignKey(s => s.WorkflowVersionId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Stages).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasEnumCheck<WorkflowVersion, VersionStatus>("WorkflowVersions", nameof(WorkflowVersion.Status));
        b.HasEnumCheck<WorkflowVersion, ReturnBehavior>("WorkflowVersions", nameof(WorkflowVersion.ReturnBehavior));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_WorkflowVersions_VersionNo", "[VersionNo] >= 1");
            t.HasCheckConstraint("CK_WorkflowVersions_PublishedAt", "[Status] = 1 OR [PublishedAt] IS NOT NULL");
        });
    }
}

internal sealed class WorkflowStageConfig : IEntityTypeConfiguration<WorkflowStage>
{
    public void Configure(EntityTypeBuilder<WorkflowStage> b)
    {
        b.ToTable("WorkflowStages", Schemas.Process, t => t.HasTrigger(ProcessTriggers.WorkflowStages));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.EscalateToRuleJson).HasColumnName("EscalateToRule").IsJson();
        b.HasIndex(x => new { x.TenantId, x.WorkflowVersionId, x.StageNo }).IsUnique()
            .HasDatabaseName("UX_WorkflowStages_TenantId_WorkflowVersionId_StageNo");
        b.HasMany(x => x.ApproverRules).WithOne().HasForeignKey(r => r.StageId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.ApproverRules).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasOne(x => x.Condition).WithOne().HasForeignKey<StageCondition>(c => c.StageId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<WorkflowStage, StageMode>("WorkflowStages", nameof(WorkflowStage.Mode));
        b.HasJsonCheck("WorkflowStages", nameof(WorkflowStage.Name), "EscalateToRule");
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_WorkflowStages_StageNo", "[StageNo] >= 1");
            t.HasCheckConstraint("CK_WorkflowStages_RequiredApprovals",
                "([Mode] = 4 AND [RequiredApprovals] >= 1) OR ([Mode] <> 4 AND [RequiredApprovals] IS NULL)");
            t.HasCheckConstraint("CK_WorkflowStages_SlaHours", "[SlaHours] IS NULL OR [SlaHours] >= 1");
        });
    }
}

internal sealed class StageApproverRuleConfig : IEntityTypeConfiguration<StageApproverRule>
{
    public void Configure(EntityTypeBuilder<StageApproverRule> b)
    {
        b.ToTable("StageApproverRules", Schemas.Process, t => t.HasTrigger(ProcessTriggers.StageApproverRules));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.TenantId, x.StageId }).HasDatabaseName("IX_StageApproverRules_TenantId_StageId");
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<StageApproverRule, ApproverRuleType>("StageApproverRules", nameof(StageApproverRule.RuleType));
        b.ToTable(t => t.HasCheckConstraint("CK_StageApproverRules_Target",
            "([RuleType] = 1 AND [UserId] IS NOT NULL AND [RoleId] IS NULL) OR " +
            "([RuleType] IN (2, 3, 4) AND [RoleId] IS NOT NULL AND [UserId] IS NULL) OR " +
            "([RuleType] IN (5, 6) AND [UserId] IS NULL AND [RoleId] IS NULL)"));
    }
}

internal sealed class StageConditionConfig : IEntityTypeConfiguration<StageCondition>
{
    public void Configure(EntityTypeBuilder<StageCondition> b)
    {
        b.ToTable("StageConditions", Schemas.Process, t => t.HasTrigger(ProcessTriggers.StageConditions));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ExpressionJson).HasColumnName("Expression").IsJson();
        b.HasIndex(x => new { x.TenantId, x.StageId }).IsUnique().HasDatabaseName("UX_StageConditions_TenantId_StageId");
        b.HasJsonCheck("StageConditions", "Expression");
    }
}

internal sealed class RequestTypeConfig : IEntityTypeConfiguration<RequestType>
{
    public void Configure(EntityTypeBuilder<RequestType> b)
    {
        b.ToTable("RequestTypes", Schemas.Process);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.IconKey).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_RequestTypes_TenantId_Code");
        // Nullable on purpose: a request type is saved before its first version exists.
        b.HasOne<RequestTypeVersion>().WithMany().HasForeignKey(x => x.CurrentVersionId).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("RequestTypes", nameof(RequestType.Name));
    }
}

internal sealed class RequestTypeVersionConfig : IEntityTypeConfiguration<RequestTypeVersion>
{
    public void Configure(EntityTypeBuilder<RequestTypeVersion> b)
    {
        b.ToTable("RequestTypeVersions", Schemas.Process, t => t.HasTrigger(ProcessTriggers.RequestTypeVersions));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Behavior)
            .HasConversion(new RequestTypeBehaviorConverter(), new RequestTypeBehaviorComparer())
            .HasColumnType("nvarchar(max)");
        b.Property(x => x.NumberingSequenceKey).HasMaxLength(30).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.RequestTypeId, x.VersionNo }).IsUnique()
            .HasDatabaseName("UX_RequestTypeVersions_TenantId_RequestTypeId_VersionNo");
        b.HasOne<RequestType>().WithMany().HasForeignKey(x => x.RequestTypeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x => x.WorkflowVersionId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<DocumentTemplate>().WithMany().HasForeignKey(x => x.DocumentTemplateId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<RequestTypeVersion, VersionStatus>("RequestTypeVersions", nameof(RequestTypeVersion.Status));
        b.HasJsonCheck("RequestTypeVersions", nameof(RequestTypeVersion.Behavior));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_RequestTypeVersions_VersionNo", "[VersionNo] >= 1");
            t.HasCheckConstraint("CK_RequestTypeVersions_PublishedAt", "[Status] = 1 OR [PublishedAt] IS NOT NULL");
        });
    }
}

internal sealed class CustomFieldDefinitionConfig : IEntityTypeConfiguration<CustomFieldDefinition>
{
    public void Configure(EntityTypeBuilder<CustomFieldDefinition> b)
    {
        b.ToTable("CustomFieldDefinitions", Schemas.Process, t => t.HasTrigger(ProcessTriggers.CustomFieldDefinitions));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.OptionsJson).HasColumnName("Options").IsJson();
        b.Property(x => x.ValidationJson).HasColumnName("Validation").IsJson();
        // OwnerId is polymorphic (version, product, supplier or PO), so it has no FK.
        b.HasIndex(x => new { x.TenantId, x.OwnerType, x.OwnerId, x.Level, x.Code }).IsUnique()
            .HasDatabaseName("UX_CustomFieldDefinitions_Owner_Level_Code");
        b.HasEnumCheck<CustomFieldDefinition, CustomFieldOwnerType>("CustomFieldDefinitions", nameof(CustomFieldDefinition.OwnerType));
        b.HasEnumCheck<CustomFieldDefinition, CustomFieldLevel>("CustomFieldDefinitions", nameof(CustomFieldDefinition.Level));
        b.HasEnumCheck<CustomFieldDefinition, CustomFieldDataType>("CustomFieldDefinitions", nameof(CustomFieldDefinition.DataType));
        b.HasJsonCheck("CustomFieldDefinitions", nameof(CustomFieldDefinition.Label), "Options", "Validation");
        b.ToTable(t => t.HasCheckConstraint("CK_CustomFieldDefinitions_Owner", "[OwnerType] <> 1 OR [OwnerId] IS NOT NULL"));
    }
}

internal sealed class DocumentTemplateConfig : IEntityTypeConfiguration<DocumentTemplate>
{
    public void Configure(EntityTypeBuilder<DocumentTemplate> b)
    {
        b.ToTable("DocumentTemplates", Schemas.Process);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.Language).HasMaxLength(10).IsUnicode(false);
        b.Property(x => x.Body).HasColumnType("nvarchar(max)");
        b.HasIndex(x => new { x.TenantId, x.DocumentType, x.Code, x.Language }).IsUnique()
            .HasDatabaseName("UX_DocumentTemplates_TenantId_DocumentType_Code_Language");
        b.HasEnumCheck<DocumentTemplate, DocumentType>("DocumentTemplates", nameof(DocumentTemplate.DocumentType));
    }
}

internal sealed class DocumentSequenceConfig : IEntityTypeConfiguration<DocumentSequence>
{
    public void Configure(EntityTypeBuilder<DocumentSequence> b)
    {
        b.ToTable("DocumentSequences", Schemas.Process);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SequenceKey).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.Prefix).HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.Pattern).HasMaxLength(60).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.SequenceKey, x.BranchId, x.CurrentPeriod }).IsUnique()
            .HasDatabaseName("UX_DocumentSequences_TenantId_Key_Branch_Period");
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<DocumentSequence, SequenceResetPolicy>("DocumentSequences", nameof(DocumentSequence.ResetPolicy));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DocumentSequences_NextValue", "[NextValue] >= 1");
            t.HasCheckConstraint("CK_DocumentSequences_Period", "([ResetPolicy] = 1 AND [CurrentPeriod] = 0) OR ([ResetPolicy] = 2 AND [CurrentPeriod] >= 2000)");
        });
    }
}
