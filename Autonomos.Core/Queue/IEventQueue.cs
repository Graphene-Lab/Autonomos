namespace Autonomos.Core;

/// <summary>
/// Durable event queue powering immediate triggers, burst micro-batching, delayed retries,
/// expired-token parking, and scheduled wakeups — with strict per-<c>AutonomoId</c> serialization.
/// </summary>
public interface IEventQueue
{
    /// <summary>
    /// Persists an event durably so callers (such as webhook endpoints) can acknowledge immediately.
    /// Returns <c>false</c> without enqueuing if a duplicate (<c>AutonomoId</c>, <c>ConnectionId</c>,
    /// <c>ExternalEventId</c>) already exists.
    /// </summary>
    Task<bool> EnqueueAsync(
        AutonomoEvent evt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Leases up to <paramref name="maxBatchSize"/> due <see cref="EventStatus.Pending"/> events
    /// (in chronological order) for a single <c>AutonomoId</c> that does not already have an active lease.
    /// Reclaims any expired <see cref="EventStatus.Processing"/> leases before selecting work.
    /// Returns <c>null</c> if no Autonomo has ready work.
    /// </summary>
    Task<EventBatch?> TryLeaseNextBatchAsync(
        int maxBatchSize,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Waits without busy-polling until new work is enqueued or the next scheduled
    /// <see cref="AutonomoEvent.AvailableAtUtc"/> / expired lease becomes due.
    /// </summary>
    Task WaitForWorkAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Extends the active lease while a long multi-tool turn is still running.
    /// Returns <c>false</c> if the lease has already expired or been settled.
    /// </summary>
    Task<bool> RenewLeaseAsync(
        string leaseId,
        TimeSpan extension,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks every event in the leased batch as <see cref="EventStatus.Completed"/> and releases the lease.
    /// </summary>
    Task CompleteAsync(
        string leaseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Settles a failed batch: retries with backoff (dead-lettering once max attempts are reached),
    /// parks for connection re-authentication, or dead-letters immediately.
    /// </summary>
    Task FailAsync(
        string leaseId,
        EventFailure failure,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves all <see cref="EventStatus.WaitingForReauth"/> events blocked on <paramref name="connectionId"/>
    /// back to <see cref="EventStatus.Pending"/> (immediately eligible) after the owner re-authenticates.
    /// Returns the number of resumed events.
    /// </summary>
    Task<int> ResumeForConnectionAsync(
        string connectionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels a <see cref="EventStatus.Pending"/> or <see cref="EventStatus.WaitingForReauth"/> event
    /// (e.g. a scheduled wakeup that is no longer needed).
    /// </summary>
    Task<bool> CancelAsync(
        string eventId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels all <see cref="EventStatus.Pending"/> and <see cref="EventStatus.WaitingForReauth"/>
    /// events for <paramref name="autonomoId"/> (used when stopping or deleting an Autonomo).
    /// Returns the number of cancelled events.
    /// </summary>
    Task<int> CancelPendingForAutonomoAsync(
        string autonomoId,
        CancellationToken cancellationToken = default);
}

public sealed record EventBatch(
    string LeaseId,
    string AutonomoId,
    string OwnerId,
    IReadOnlyList<AutonomoEvent> Events,
    DateTimeOffset LeaseExpiresAtUtc);

public enum EventFailureAction
{
    Retry,
    WaitForReauth,
    DeadLetter
}

public sealed record EventFailure(
    EventFailureAction Action,
    string Error,
    TimeSpan? RetryDelay = null,
    string? BlockedByConnectionId = null)
{
    public static EventFailure Retry(string error, TimeSpan retryDelay) =>
        new(EventFailureAction.Retry, error, RetryDelay: retryDelay);

    public static EventFailure WaitForReauth(string connectionId, string error) =>
        new(EventFailureAction.WaitForReauth, error, BlockedByConnectionId: connectionId);

    public static EventFailure DeadLetter(string error) =>
        new(EventFailureAction.DeadLetter, error);
}
