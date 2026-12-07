namespace SmartProcure.Domain.Common;

/// <summary>
/// Something that happened to a document, in business terms ("RequestSubmitted", "PoIssued").
/// Saved as a BusinessEvents row (activity timeline) and an outbox message (notifications, follow-up work)
/// in the same transaction as the change that raised it.
/// </summary>
/// <param name="Data">Small, serializable details for the timeline and handlers; never a whole document.</param>
public sealed record BusinessEventOccurred(
    string EventType, string SubjectType, Guid SubjectId, DateTime OccurredAt, IReadOnlyDictionary<string, object?>? Data = null)
    : IDomainEvent;

/// <summary>Keeps a property's values out of AuditLogs (password hashes, secrets, tokens).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditIgnoreAttribute : Attribute;

/// <summary>No AuditLogs rows for this entity: it is itself a history or log table.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NotAuditedAttribute : Attribute;
