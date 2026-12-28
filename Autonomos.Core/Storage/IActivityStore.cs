namespace Autonomos.Core.Storage;

/// <summary>
/// Single append-only chronological activity store per Autonomo — the permanent source of truth for
/// owner chat messages, raw external/system events, and completed turn outcomes.
/// Keeping one write port prevents accidental double-writes while still letting storage adapters
/// organize or index entries by <see cref="ActivityKind"/> internally.
/// </summary>
public interface IActivityStore
{
    /// <summary>
    /// Appends an immutable <see cref="ActivityEntry"/> to the Autonomo's timeline.
    /// </summary>
    Task AppendAsync(
        ActivityEntry entry,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches a single entry by ID, scoped to <paramref name="autonomoId"/> so one Autonomo
    /// can never read another Autonomo's history (backs <c>get_event(id)</c>).
    /// </summary>
    Task<ActivityEntry?> GetByIdAsync(
        string autonomoId,
        string entryId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries timeline entries for <paramref name="autonomoId"/> in chronological order using
    /// optional filters on <paramref name="query"/> (kind, date range, and limit).
    /// When <paramref name="query"/> is <c>null</c>, defaults apply (latest 50 entries of all kinds).
    /// When <see cref="ActivityQuery.Limit"/> is set, returns the most recent matching entries up to that limit.
    /// </summary>
    Task<IReadOnlyList<ActivityEntry>> GetAsync(
        string autonomoId,
        ActivityQuery? query = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes all timeline entries for <paramref name="autonomoId"/> (used when deleting an Autonomo).
    /// </summary>
    Task DeleteByAutonomoAsync(
        string autonomoId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Optional filters for querying an Autonomo's activity timeline via <see cref="IActivityStore.GetAsync"/>.
/// </summary>
public sealed record ActivityQuery(
    ActivityKind? Kind = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    int? Limit = 50);

public enum ActivityKind
{
    /// <summary>Owner message, Autonomo <c>notify_user</c> reply, or server <c>SystemAlert</c>.</summary>
    ChatMessage,

    /// <summary>Full raw incoming external connector, scheduled wakeup, or system event.</summary>
    ExternalEvent,

    /// <summary>Completed turn record (tool actions taken and internal agent note).</summary>
    TurnOutcome
}

/// <summary>
/// Envelope POCO representing one entry in an Autonomo's chronological activity log.
/// Exactly one of <see cref="Chat"/>, <see cref="Event"/>, or <see cref="Turn"/> is populated
/// matching <see cref="Kind"/>, avoiding polymorphic serialization issues across storage adapters.
/// </summary>
public sealed class ActivityEntry
{
    public string Id { get; set; } = string.Empty;

    public string AutonomoId { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public ActivityKind Kind { get; set; }

    public DateTime TimestampUtc { get; set; }

    /// <summary>Populated when <see cref="Kind"/> is <see cref="ActivityKind.ChatMessage"/>.</summary>
    public ChatMessage? Chat { get; set; }

    /// <summary>Populated when <see cref="Kind"/> is <see cref="ActivityKind.ExternalEvent"/>.</summary>
    public StoredEvent? Event { get; set; }

    /// <summary>Populated when <see cref="Kind"/> is <see cref="ActivityKind.TurnOutcome"/>.</summary>
    public AutonomoTurn? Turn { get; set; }
}

/// <summary>
/// Full raw incoming event payload archived in <see cref="IActivityStore"/> for on-demand lookup
/// via <c>get_event(id)</c> and full activity inspection.
/// </summary>
public sealed class StoredEvent
{
    public string EventId { get; set; } = string.Empty;

    /// <summary>Origin identifier, e.g. "clickup", "email", "odoo", "scheduler", "system".</summary>
    public string Source { get; set; } = string.Empty;

    public TrustRole TrustRole { get; set; }

    /// <summary>Specific event type, e.g. "taskCommentPosted", "email.received", "wakeup.fired".</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Deterministic one-line summary formatted by the connector or scheduler.</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Full raw structured payload kept off the rolling prompt and fetched on demand.</summary>
    public string PayloadJson { get; set; } = string.Empty;

    public string? ConnectionId { get; set; }

    public string? ExternalEventId { get; set; }

    public string? ExternalActorId { get; set; }

    public DateTime OccurredAtUtc { get; set; }
}
