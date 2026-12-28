namespace Autonomos.Core;

/// <summary>
/// Persisted rolling memory for a single Autonomo: a compacted summary of older turns plus
/// the recent verbatim turns not yet folded into the summary.
/// Kept as a simple POCO (parameterless constructor + public get/set) so any storage adapter can persist it.
/// </summary>
public sealed class AutonomoMemory
{
    public string AutonomoId { get; set; } = string.Empty;

    /// <summary>
    /// Compacted summary of older turns (preserves <c>(#eventId)</c> references for on-demand lookup).
    /// </summary>
    public string RollingSummary { get; set; } = string.Empty;

    /// <summary>
    /// Latest turns not yet folded into <see cref="RollingSummary"/>.
    /// When the compaction threshold is reached (e.g. 25 turns), the oldest turns are folded into
    /// <see cref="RollingSummary"/> while the newest ones remain verbatim.
    /// </summary>
    public List<AutonomoTurn> RecentTurns { get; set; } = [];

    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>
/// One completed wake-up cycle of an Autonomo: the incoming trigger event(s) paired with
/// the actions the Autonomo took and its internal note.
/// </summary>
public sealed class AutonomoTurn
{
    public string TurnId { get; set; } = string.Empty;

    /// <summary>
    /// One or more incoming events processed together in this turn.
    /// </summary>
    public List<TurnEvent> Events { get; set; } = [];

    /// <summary>
    /// Outbound tool calls executed during this turn (connector actions, <c>notify_user</c>, <c>schedule_wakeup</c>, etc.).
    /// </summary>
    public List<TurnAction> Actions { get; set; } = [];

    /// <summary>
    /// The Autonomo's final internal note/reply for this turn (not auto-sent to the owner).
    /// </summary>
    public string AgentNote { get; set; } = string.Empty;

    /// <summary>
    /// True if the Autonomo called <c>notify_user</c> during this turn.
    /// </summary>
    public bool NotifiedUser { get; set; }

    public DateTime CompletedAtUtc { get; set; }
}

/// <summary>
/// Compact record of an incoming event stored inside <see cref="AutonomoTurn.Events"/>.
/// The full raw payload stays stored separately under <see cref="EventId"/> for on-demand lookup.
/// </summary>
public sealed class TurnEvent
{
    public string EventId { get; set; } = string.Empty;

    /// <summary>
    /// Origin identifier, e.g. "clickup", "email", "telegram", "web", "scheduler", "system".
    /// </summary>
    public string Source { get; set; } = string.Empty;

    public TrustRole TrustRole { get; set; }

    /// <summary>
    /// Deterministic, human-readable event message formatted by the connector or channel.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    public DateTime TimestampUtc { get; set; }
}

/// <summary>
/// Compact record of a single tool call made by the Autonomo during a turn.
/// </summary>
public sealed class TurnAction
{
    public string ToolName { get; set; } = string.Empty;

    /// <summary>
    /// One-line deterministic summary of the action and outcome (e.g. "add_comment(taskId=42) -> ok").
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    public bool Succeeded { get; set; }
}
