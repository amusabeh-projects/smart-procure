namespace SmartProcure.Application.Abstractions;

/// <summary>
/// Hands out document numbers (spec 5.1). Each call takes the next value in its own short transaction on its own
/// connection, so a long document save never holds the sequence lock. If the document save then fails, that number
/// becomes a gap: gaps are allowed, duplicates never are (UX (TenantId, Number) on every document table).
/// Call it at submit or issue time, not when a draft is created.
/// </summary>
public interface IDocumentNumberService
{
    /// <param name="sequenceKey">A process.DocumentSequences key, e.g. "PO" or a request type's "REQ-IT".</param>
    /// <param name="branchId">Uses the branch's own sequence when it has one, otherwise the organization-wide one.</param>
    /// <param name="documentDate">Decides the year for yearly sequences, in the organization's own calendar.</param>
    Task<string> NextAsync(string sequenceKey, Guid? branchId, DateOnly documentDate, CancellationToken ct = default);
}
