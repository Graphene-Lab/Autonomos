namespace Autonomos.Core;

public enum EventKind
{
    OwnerMessage,
    ConnectorEvent,
    ScheduledWakeup,
    System
}

public enum EventStatus
{
    Pending,
    Processing,
    Completed,
    WaitingForReauth,
    DeadLettered,
    Cancelled
}

/// <summary>
/// Persisted queue item representing a single trigger for an Autonomo (owner message, external
/// connector event, scheduled wakeup, or system lifecycle event).
/// Kept as a simple POCO (parameterless constructor + public get/set) so any queue/storage adapter can persist it.
/// </summary>
public sealed class AutonomoEvent
{
    public string Id { get; set; } = string.Empty;

    public string AutonomoId { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public EventKind Kind { get; set; }

    public TrustRole TrustRole { get; set; }

    /// <summary>
    /// Origin identifier, e.g. "clickup", "email", "telegram", "web", "scheduler", "system".
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Account-level connection that produced this event (null for Web UI, scheduler, or system events).
    /// </summary>
    public string? ConnectionId { get; set; }

    /// <summary>
    /// Provider-assigned event/message ID, used with (<see cref="AutonomoId"/>, <see cref="ConnectionId"/>)
    /// to deduplicate webhook retries and overlapping cursor polls.
    /// </summary>
    public string? ExternalEventId { get; set; }

    /// <summary>
    /// External sender/actor ID when applicable (e.g. commenter ID, email sender).
    /// </summary>
    public string? ExternalActorId { get; set; }

    /// <summary>
    /// Specific event type, e.g. "taskCommentPosted", "owner.message", "wakeup.fired", "autonomo.created".
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Short deterministic one-line summary used in <see cref="AutonomoMemory"/> and activity views.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Full structured payload (raw connector data, message text, or wakeup context),
    /// passed to the live turn and archived in <c>IActivityStore</c> for on-demand lookup via <c>get_event(id)</c>.
    /// </summary>
    public string PayloadJson { get; set; } = string.Empty;

    public EventStatus Status { get; set; } = EventStatus.Pending;

    public int AttemptCount { get; set; }

    public string? LastError { get; set; }

    /// <summary>
    /// Set while <see cref="Status"/> is <see cref="EventStatus.WaitingForReauth"/> so events
    /// automatically resume once that connection is re-authenticated.
    /// </summary>
    public string? BlockedByConnectionId { get; set; }

    /// <summary>
    /// Active worker lease token while <see cref="Status"/> is <see cref="EventStatus.Processing"/>.
    /// </summary>
    public string? LeaseId { get; set; }

    /// <summary>
    /// When the event occurred at its source.
    /// </summary>
    public DateTime OccurredAtUtc { get; set; }

    /// <summary>
    /// Earliest UTC time this event may be leased by a worker.
    /// Equals <see cref="CreatedAtUtc"/> for immediate events; in the future for scheduled wakeups and retry backoff.
    /// </summary>
    public DateTime AvailableAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? LeaseExpiresAtUtc { get; set; }

    public DateTime? ProcessedAtUtc { get; set; }
}
