namespace SmartProcure.Application.Abstractions;

/// <param name="Type">The event type, e.g. "PoIssued".</param>
/// <param name="Payload">JSON written by the code that raised the event.</param>
/// <param name="Attempt">1 on the first delivery, then 2, 3… on retries.</param>
public sealed record OutboxEnvelope(Guid Id, Guid? TenantId, string Type, string Payload, int Attempt);

/// <summary>
/// Handles outbox messages of the types it accepts. Runs in its own scope with the message's tenant
/// already set in <see cref="ITenantContext"/>, so it can use IAppDbContext normally.
/// Must be idempotent: a message can be delivered more than once (for example after a crash).
/// </summary>
public interface IOutboxHandler
{
    bool CanHandle(string type);
    Task HandleAsync(OutboxEnvelope message, CancellationToken ct);
}

/// <summary>Delivers pending outbox messages to their handlers. Several processors can run at once.</summary>
public interface IOutboxProcessor
{
    /// <returns>How many messages were taken in this batch (delivered or scheduled for retry).</returns>
    Task<int> ProcessBatchAsync(int batchSize, CancellationToken ct);
}
