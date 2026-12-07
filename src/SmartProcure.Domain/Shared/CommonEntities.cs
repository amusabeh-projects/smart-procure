using System.Security.Cryptography;
using System.Text;
using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Shared;

// common schema (Phase 2 spec 4.8): attachments, exchange rates, notifications, the outbox,
// job runs, and the three history tables (AuditLogs, BusinessEvents, DocumentSnapshots).

public enum ScanStatus : byte
{
    Pending = 1,
    Clean = 2,
    Infected = 3,
}

public enum ExchangeRateSource : byte
{
    Manual = 1,
    Feed = 2,
}

public enum NotificationChannel : byte
{
    InApp = 1,
    Email = 2,
}

public enum JobRunStatus : byte
{
    Running = 1,
    Succeeded = 2,
    Failed = 3,
}

public enum AuditAction : byte
{
    Create = 1,
    Update = 2,
    Delete = 3,
    SoftDelete = 4,
}

internal static class Text
{
    public static string Required(string? value, string code, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(code, "A value is required.");
        }
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException(code, $"At most {maxLength} characters.");
        }
        return trimmed;
    }

    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string Currency(string code, string error) =>
        code is { Length: 3 } && code.All(char.IsAsciiLetterUpper) ? code : throw new DomainException(error, "Use a 3-letter ISO currency code.");
}

// ---------------------------------------------------------------- Attachments

/// <summary>
/// A file attached to any document or master record. The bytes live in blob storage under
/// <c>tenants/{TenantId}/…</c> (a CHECK constraint ties the path to the row's tenant); downloads are
/// allowed only once the virus scan reports Clean.
/// </summary>
public sealed class Attachment : AuditableTenantEntity
{
    public const long MaxSizeBytes = 25L * 1024 * 1024;

    private Attachment() { }

    public Attachment(string entityType, Guid entityId, string fileName, string contentType, long sizeBytes, byte[] sha256, string blobPath, Guid? uploadedBy)
    {
        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes)
        {
            throw new DomainException("attachment.size", $"Files must be between 1 byte and {MaxSizeBytes / 1024 / 1024} MB.");
        }
        if (sha256 is not { Length: 32 })
        {
            throw new DomainException("attachment.hash", "A SHA-256 hash (32 bytes) is required.");
        }
        EntityType = Text.Required(entityType, "attachment.entity", 100);
        EntityId = entityId;
        // Keep only the name: browsers may send a full client path, with / or \ separators on any OS.
        FileName = Text.Required(fileName[(fileName.LastIndexOfAny(['/', '\\']) + 1)..], "attachment.file-name", 255);
        ContentType = Text.Required(contentType, "attachment.content-type", 127);
        SizeBytes = sizeBytes;
        Sha256 = sha256;
        BlobPath = Text.Required(blobPath, "attachment.blob-path", 400);
        if (!BlobPath.StartsWith("tenants/", StringComparison.Ordinal))
        {
            throw new DomainException("attachment.blob-path", "Blob paths start with tenants/{TenantId}/.");
        }
        UploadedBy = uploadedBy;
        ScanStatus = ScanStatus.Pending;
    }

    public string EntityType { get; private set; } = null!;
    public Guid EntityId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public byte[] Sha256 { get; private set; } = null!;
    public string BlobPath { get; private set; } = null!;
    public ScanStatus ScanStatus { get; private set; }
    public Guid? UploadedBy { get; private set; }

    public bool CanDownload => ScanStatus == ScanStatus.Clean;

    public void RecordScan(ScanStatus result)
    {
        if (ScanStatus != ScanStatus.Pending || result == ScanStatus.Pending)
        {
            throw new DomainException("attachment.scan", "A file is scanned once, to Clean or Infected.");
        }
        ScanStatus = result;
    }
}

// ---------------------------------------------------------------- Exchange rates

/// <summary>How many units of the organization's base currency one unit of FromCurrency buys, from EffectiveDate on.</summary>
public sealed class ExchangeRate : AuditableTenantEntity
{
    private ExchangeRate() { }

    public ExchangeRate(string fromCurrency, string toCurrency, decimal rate, DateOnly effectiveDate, ExchangeRateSource source)
    {
        FromCurrency = Text.Currency(fromCurrency, "rate.currency");
        ToCurrency = Text.Currency(toCurrency, "rate.currency");
        if (FromCurrency == ToCurrency)
        {
            throw new DomainException("rate.same-currency", "A rate needs two different currencies.");
        }
        if (rate <= 0)
        {
            throw new DomainException("rate.value", "The rate must be greater than zero.");
        }
        Rate = decimal.Round(rate, 8, MidpointRounding.ToEven);
        EffectiveDate = effectiveDate;
        Source = source;
    }

    public string FromCurrency { get; private set; } = null!;
    public string ToCurrency { get; private set; } = null!;
    public decimal Rate { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public ExchangeRateSource Source { get; private set; }
}

// ---------------------------------------------------------------- Notifications

[NotAudited] // high volume and personal; the outbox and BusinessEvents already record why it was sent
public sealed class Notification : TenantEntity
{
    private Notification() { }

    public Notification(Guid recipientUserId, string type, string titleKey, string payloadJson, string? linkUrl, DateTime createdAt)
    {
        RecipientUserId = recipientUserId;
        Type = Text.Required(type, "notification.type", 100);
        TitleKey = Text.Required(titleKey, "notification.title", 200);
        Payload = Text.Required(payloadJson, "notification.payload", int.MaxValue);
        LinkUrl = Text.Optional(linkUrl);
        CreatedAt = createdAt;
    }

    public Guid RecipientUserId { get; private set; }
    public string Type { get; private set; } = null!;
    public string TitleKey { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public string? LinkUrl { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void MarkRead(DateTime at) => ReadAt ??= at;
}

/// <summary>Which event sends which notification, to whom (RecipientRule JSON, e.g. {"role":"Purchaser"}), on which channel.</summary>
public sealed class NotificationRule : AuditableTenantEntity
{
    private NotificationRule() { }

    public NotificationRule(string eventType, NotificationChannel channel, string recipientRuleJson, Guid? templateId)
    {
        EventType = Text.Required(eventType, "notification-rule.event", 100);
        Channel = channel;
        RecipientRule = Text.Required(recipientRuleJson, "notification-rule.recipients", int.MaxValue);
        TemplateId = templateId;
        IsEnabled = true;
    }

    public string EventType { get; private set; } = null!;
    public NotificationChannel Channel { get; private set; }
    public string RecipientRule { get; private set; } = null!;
    public bool IsEnabled { get; private set; }
    public Guid? TemplateId { get; private set; }

    public void Enable() => IsEnabled = true;
    public void Disable() => IsEnabled = false;
}

public sealed class NotificationTemplate : AuditableTenantEntity
{
    private NotificationTemplate() { }

    public NotificationTemplate(string code, NotificationChannel channel, string language, string? subject, string body)
    {
        Code = Text.Required(code, "template.code", 100);
        Channel = channel;
        Language = Text.Required(language, "template.language", 10);
        if (channel == NotificationChannel.Email && string.IsNullOrWhiteSpace(subject))
        {
            throw new DomainException("template.subject", "Email templates need a subject.");
        }
        Subject = Text.Optional(subject);
        Body = Text.Required(body, "template.body", int.MaxValue);
    }

    public string Code { get; private set; } = null!;
    public NotificationChannel Channel { get; private set; }
    public string Language { get; private set; } = null!;
    public string? Subject { get; private set; }
    public string Body { get; private set; } = null!;

    public void Update(string? subject, string body)
    {
        if (Channel == NotificationChannel.Email && string.IsNullOrWhiteSpace(subject))
        {
            throw new DomainException("template.subject", "Email templates need a subject.");
        }
        Subject = Text.Optional(subject);
        Body = Text.Required(body, "template.body", int.MaxValue);
    }
}

// ---------------------------------------------------------------- Outbox and job runs (platform-processed)

/// <summary>
/// A message written in the same transaction as the change that caused it, then delivered by the
/// outbox processor (as app_platform). TenantId is set for tenant events and carried to the handler,
/// which runs with that tenant's context. Not tenant-filtered: app_tenant may only INSERT here.
/// </summary>
public sealed class OutboxMessage : Entity
{
    public const int MaxAttempts = 10;

    private OutboxMessage() { }

    public OutboxMessage(Guid? tenantId, string type, string payloadJson, DateTime occurredAt)
    {
        TenantId = tenantId;
        Type = Text.Required(type, "outbox.type", 200);
        Payload = Text.Required(payloadJson, "outbox.payload", int.MaxValue);
        OccurredAt = occurredAt;
    }

    public Guid? TenantId { get; private set; }
    public string Type { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? NextAttemptAt { get; private set; }
    public string? Error { get; private set; }
}

public sealed class BackgroundJobRun : Entity
{
    private BackgroundJobRun() { }

    public BackgroundJobRun(string jobName, Guid? tenantId, DateTime startedAt)
    {
        JobName = Text.Required(jobName, "job.name", 100);
        TenantId = tenantId;
        StartedAt = startedAt;
        Status = JobRunStatus.Running;
    }

    public Guid? TenantId { get; private set; }
    public string JobName { get; private set; } = null!;
    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public JobRunStatus Status { get; private set; }
    public int ItemsProcessed { get; private set; }
    public string? Error { get; private set; }
}

// ---------------------------------------------------------------- History (append-only)

/// <summary>Who changed which fields of a row, from what to what. Written by the AuditInterceptor in the same SaveChanges.</summary>
[NotAudited]
public sealed class AuditLog : TenantEntity
{
    private AuditLog() { }

    public AuditLog(string entityType, Guid entityId, AuditAction action, string changesJson,
        Guid? userId, Guid? onBehalfOfUserId, string correlationId, DateTime occurredAt)
    {
        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        Changes = changesJson;
        UserId = userId;
        OnBehalfOfUserId = onBehalfOfUserId;
        CorrelationId = correlationId;
        OccurredAt = occurredAt;
    }

    public string EntityType { get; private set; } = null!;
    public Guid EntityId { get; private set; }
    public AuditAction Action { get; private set; }

    /// <summary>JSON object: { "Field": { "old": …, "new": … } }, changed fields only.</summary>
    public string Changes { get; private set; } = null!;

    public Guid? UserId { get; private set; }
    public Guid? OnBehalfOfUserId { get; private set; }
    public string CorrelationId { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }
}

/// <summary>What happened to a document in business terms; feeds activity timelines.</summary>
[NotAudited]
public sealed class BusinessEvent : TenantEntity
{
    private BusinessEvent() { }

    public BusinessEvent(string eventType, string subjectType, Guid subjectId, Guid? actorUserId, string? dataJson, DateTime occurredAt)
    {
        EventType = Text.Required(eventType, "event.type", 100);
        SubjectType = Text.Required(subjectType, "event.subject", 100);
        SubjectId = subjectId;
        ActorUserId = actorUserId;
        Data = Text.Optional(dataJson);
        OccurredAt = occurredAt;
    }

    public string EventType { get; private set; } = null!;
    public string SubjectType { get; private set; } = null!;
    public Guid SubjectId { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string? Data { get; private set; }
    public DateTime OccurredAt { get; private set; }
}

/// <summary>The full document as it was when submitted, approved or issued, with a SHA-256 of the JSON.</summary>
[NotAudited]
public sealed class DocumentSnapshot : TenantEntity
{
    private DocumentSnapshot() { }

    public DocumentSnapshot(string documentType, Guid documentId, int version, string contentJson, DateTime createdAt)
    {
        if (version < 1)
        {
            throw new DomainException("snapshot.version", "Versions start at 1.");
        }
        DocumentType = Text.Required(documentType, "snapshot.type", 100);
        DocumentId = documentId;
        Version = version;
        Content = Text.Required(contentJson, "snapshot.content", int.MaxValue);
        ContentHash = SHA256.HashData(Encoding.UTF8.GetBytes(Content));
        CreatedAt = createdAt;
    }

    public string DocumentType { get; private set; } = null!;
    public Guid DocumentId { get; private set; }
    public int Version { get; private set; }
    public string Content { get; private set; } = null!;
    public byte[] ContentHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public bool IsIntact => SHA256.HashData(Encoding.UTF8.GetBytes(Content)).AsSpan().SequenceEqual(ContentHash);
}
