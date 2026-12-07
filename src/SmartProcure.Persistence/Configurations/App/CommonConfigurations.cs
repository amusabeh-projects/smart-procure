using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Shared;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

// Phase 2 spec, section 4.8 (common schema). AuditLogs, BusinessEvents and DocumentSnapshots are
// append-only (DENY UPDATE, DELETE to app_tenant). OutboxMessages and BackgroundJobRuns are not
// tenant-filtered: app_tenant may only insert outbox rows; the processor reads them as app_platform.

internal sealed class AttachmentConfig : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> b)
    {
        b.ToTable("Attachments", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.EntityType).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.FileName).HasMaxLength(255);
        b.Property(x => x.ContentType).HasMaxLength(127).IsUnicode(false);
        b.Property(x => x.Sha256).HasColumnType("binary(32)");
        b.Property(x => x.BlobPath).HasMaxLength(400).IsUnicode(false);
        b.Ignore(x => x.CanDownload);
        b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId }).HasDatabaseName("IX_Attachments_TenantId_Entity");
        b.HasEnumCheck<Attachment, ScanStatus>("Attachments", nameof(Attachment.ScanStatus));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Attachments_Size", "[SizeBytes] > 0");
            // The blob path must sit in this row's tenant folder, so a row can never point at another tenant's file.
            t.HasCheckConstraint("CK_Attachments_BlobPath", "[BlobPath] LIKE 'tenants/' + CONVERT(varchar(36), [TenantId]) + '/%'");
        });
    }
}

internal sealed class ExchangeRateConfig : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> b)
    {
        b.ToTable("ExchangeRates", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.FromCurrency).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.ToCurrency).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.Rate).HasPrecision(19, 8);
        b.HasIndex(x => new { x.TenantId, x.FromCurrency, x.ToCurrency, x.EffectiveDate }).IsUnique()
            .HasDatabaseName("UX_ExchangeRates_TenantId_From_To_EffectiveDate");
        b.HasEnumCheck<ExchangeRate, ExchangeRateSource>("ExchangeRates", nameof(ExchangeRate.Source));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ExchangeRates_Rate", "[Rate] > 0");
            t.HasCheckConstraint("CK_ExchangeRates_Currencies", "[FromCurrency] <> [ToCurrency]");
        });
    }
}

internal sealed class NotificationConfig : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("Notifications", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Type).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.TitleKey).HasMaxLength(200).IsUnicode(false);
        b.Property(x => x.Payload).IsJson();
        b.Property(x => x.LinkUrl).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.RecipientUserId, x.ReadAt, x.CreatedAt }).IsDescending(false, false, false, true)
            .HasDatabaseName("IX_Notifications_TenantId_Recipient_ReadAt_CreatedAt");
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("Notifications", nameof(Notification.Payload));
    }
}

internal sealed class NotificationRuleConfig : IEntityTypeConfiguration<NotificationRule>
{
    public void Configure(EntityTypeBuilder<NotificationRule> b)
    {
        b.ToTable("NotificationRules", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.EventType).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.RecipientRule).IsJson();
        b.HasIndex(x => new { x.TenantId, x.EventType }).HasDatabaseName("IX_NotificationRules_TenantId_EventType");
        b.HasOne<NotificationTemplate>().WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<NotificationRule, NotificationChannel>("NotificationRules", nameof(NotificationRule.Channel));
        b.HasJsonCheck("NotificationRules", nameof(NotificationRule.RecipientRule));
    }
}

internal sealed class NotificationTemplateConfig : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> b)
    {
        b.ToTable("NotificationTemplates", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.Language).HasMaxLength(10).IsUnicode(false);
        b.Property(x => x.Subject).HasMaxLength(300);
        b.Property(x => x.Body).HasColumnType("nvarchar(max)");
        b.HasIndex(x => new { x.TenantId, x.Code, x.Channel, x.Language }).IsUnique()
            .HasDatabaseName("UX_NotificationTemplates_TenantId_Code_Channel_Language");
        b.HasEnumCheck<NotificationTemplate, NotificationChannel>("NotificationTemplates", nameof(NotificationTemplate.Channel));
    }
}

internal sealed class OutboxMessageConfig : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable("OutboxMessages", Schemas.Common);
        b.HasKey(x => x.Id);
        // No store-generated values (no defaults, no rowversion): EF then inserts without an OUTPUT
        // clause, which app_tenant could not run, because it has INSERT but no SELECT on this table.
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Type).HasMaxLength(200).IsUnicode(false);
        b.Property(x => x.Payload).IsJson();
        b.Property(x => x.Error).HasMaxLength(2000);
        b.HasIndex(x => new { x.ProcessedAt, x.NextAttemptAt }).HasFilter("[ProcessedAt] IS NULL")
            .HasDatabaseName("IX_OutboxMessages_Pending");
        b.HasJsonCheck("OutboxMessages", nameof(OutboxMessage.Payload));
        b.ToTable(t => t.HasCheckConstraint("CK_OutboxMessages_Attempts", "[Attempts] >= 0"));
    }
}

internal sealed class BackgroundJobRunConfig : IEntityTypeConfiguration<BackgroundJobRun>
{
    public void Configure(EntityTypeBuilder<BackgroundJobRun> b)
    {
        b.ToTable("BackgroundJobRuns", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.JobName).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.Error).HasMaxLength(2000);
        b.HasIndex(x => new { x.JobName, x.StartedAt }).IsDescending(false, true).HasDatabaseName("IX_BackgroundJobRuns_JobName_StartedAt");
        b.HasEnumCheck<BackgroundJobRun, JobRunStatus>("BackgroundJobRuns", nameof(BackgroundJobRun.Status));
    }
}

internal sealed class AuditLogConfig : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.EntityType).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.Changes).IsJson();
        b.Property(x => x.CorrelationId).HasMaxLength(64).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId, x.OccurredAt }).HasDatabaseName("IX_AuditLogs_TenantId_Entity_OccurredAt");
        b.HasEnumCheck<AuditLog, AuditAction>("AuditLogs", nameof(AuditLog.Action));
        b.HasJsonCheck("AuditLogs", nameof(AuditLog.Changes));
    }
}

internal sealed class BusinessEventConfig : IEntityTypeConfiguration<BusinessEvent>
{
    public void Configure(EntityTypeBuilder<BusinessEvent> b)
    {
        b.ToTable("BusinessEvents", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.EventType).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.SubjectType).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.Data).IsJson();
        b.HasIndex(x => new { x.TenantId, x.SubjectType, x.SubjectId, x.OccurredAt }).HasDatabaseName("IX_BusinessEvents_TenantId_Subject_OccurredAt");
        b.HasJsonCheck("BusinessEvents", nameof(BusinessEvent.Data));
    }
}

internal sealed class DocumentSnapshotConfig : IEntityTypeConfiguration<DocumentSnapshot>
{
    public void Configure(EntityTypeBuilder<DocumentSnapshot> b)
    {
        b.ToTable("DocumentSnapshots", Schemas.Common);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.DocumentType).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.Content).IsJson();
        b.Property(x => x.ContentHash).HasColumnType("binary(32)");
        b.Ignore(x => x.IsIntact);
        b.HasIndex(x => new { x.TenantId, x.DocumentType, x.DocumentId, x.Version }).IsUnique()
            .HasDatabaseName("UX_DocumentSnapshots_TenantId_Document_Version");
        b.HasJsonCheck("DocumentSnapshots", nameof(DocumentSnapshot.Content));
        b.ToTable(t => t.HasCheckConstraint("CK_DocumentSnapshots_Version", "[Version] >= 1"));
    }
}
