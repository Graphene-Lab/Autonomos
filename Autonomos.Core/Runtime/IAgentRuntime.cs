namespace Autonomos.Core;

/// <summary>
/// Port isolating the AI execution engine (e.g. <c>AIOrchestrator</c> / <c>AgentHarness</c>)
/// from core Autonomo orchestration. Handles both executing a single turn and compacting older turns.
/// </summary>
public interface IAgentRuntime
{
    /// <summary>
    /// Runs one turn for an Autonomo given its instruction, memory, new incoming event(s),
    /// allowed tool names, and per-turn connection credentials (injected at the C# tool boundary,
    /// never placed in the LLM prompt).
    /// </summary>
    Task<AgentTurnResult> ExecuteTurnAsync(
        AgentTurnRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Folds older verbatim turns into the Autonomo's <see cref="AutonomoMemory.RollingSummary"/>
    /// while preserving <c>(#eventId)</c> references for on-demand lookup via <c>get_event(id)</c>.
    /// </summary>
    Task<string> SummarizeTurnsAsync(
        string existingSummary,
        IReadOnlyList<AutonomoTurn> turnsToFold,
        CancellationToken cancellationToken = default);
}

public sealed record AgentTurnRequest(
    string AutonomoId,
    string OwnerId,
    string Instruction,
    string RollingSummary,
    IReadOnlyList<AutonomoTurn> RecentTurns,
    IReadOnlyList<ChatMessage> RecentChatMessages,
    IReadOnlyList<IncomingTurnEvent> IncomingEvents,
    IReadOnlyList<string> EnabledToolNames,
    IReadOnlyList<TurnConnection> Connections);

/// <summary>
/// Full incoming event passed into a live turn (includes <see cref="PayloadJson"/> so the agent
/// sees complete details now, while only the compact <see cref="Summary"/> is kept in <see cref="AutonomoMemory"/>).
/// </summary>
public sealed record IncomingTurnEvent(
    string EventId,
    string Source,
    TrustRole TrustRole,
    string EventType,
    string Summary,
    string PayloadJson,
    DateTimeOffset TimestampUtc);

/// <summary>
/// Scoped credentials for one attached connection during a single turn.
/// Passed to C# tools via per-turn execution context — never included in LLM prompts.
/// </summary>
public sealed record TurnConnection(
    string ConnectionId,
    string ProviderId,
    IReadOnlyDictionary<string, string> Credentials,
    string? Scope = null);

public enum TurnOutcomeStatus
{
    Succeeded,
    Skipped,
    TransientError,
    ConnectionNeedsReauth,
    PermanentError
}

public sealed record AgentTurnResult(
    TurnOutcomeStatus Status,
    string AgentNote,
    IReadOnlyList<TurnAction> Actions,
    bool NotifiedUser,
    string? Error = null,
    string? ExpiredConnectionId = null)
{
    public static AgentTurnResult Success(
        string agentNote,
        IReadOnlyList<TurnAction> actions,
        bool notifiedUser) =>
        new(TurnOutcomeStatus.Succeeded, agentNote, actions, notifiedUser);

    public static AgentTurnResult TransientFailure(string error) =>
        new(TurnOutcomeStatus.TransientError, string.Empty, [], false, Error: error);

    public static AgentTurnResult NeedsReauth(string connectionId, string error) =>
        new(TurnOutcomeStatus.ConnectionNeedsReauth, string.Empty, [], false, Error: error, ExpiredConnectionId: connectionId);

    public static AgentTurnResult PermanentFailure(string error) =>
        new(TurnOutcomeStatus.PermanentError, string.Empty, [], false, Error: error);
}

/// <summary>
/// Canonical tool class names for the built-in Autonomo tools provided by the runtime adapter.
/// Shared in <c>Autonomos.Core</c> so orchestration and runtime adapters stay in sync without
/// referencing concrete tool classes.
/// </summary>
public static class AutonomoBuiltInTools
{
    public const string NotifyUser = "NotifyUserTool";
    public const string GetEvent = "GetEventTool";
    public const string ScheduleWakeup = "ScheduleWakeupTool";
    public const string UpdateInstruction = "UpdateInstructionTool";
}
