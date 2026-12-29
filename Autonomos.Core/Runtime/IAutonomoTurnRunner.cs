namespace Autonomos.Core;

/// <summary>
/// Orchestrates a single wake-up turn for an Autonomo: loads its definition, memory, and
/// connection credentials, executes the turn via <see cref="IAgentRuntime"/>, appends the
/// completed <see cref="AutonomoTurn"/> to memory, and compacts older turns when the threshold is reached.
/// </summary>
public interface IAutonomoTurnRunner
{
    /*
     * Planned flow:
     * 1. Load Autonomo definition, AutonomoMemory, and attached Connection credentials.
     * 2. Call IAgentRuntime.ExecuteTurnAsync(...) with Instruction, memory, and incoming events.
     * 3. If Succeeded: append new AutonomoTurn to RecentTurns; if count >= threshold (e.g. 25),
     *    call IAgentRuntime.SummarizeTurnsAsync(...) on the oldest 20 and keep the newest 5; save memory.
     * 4. Return AutonomoTurnResult so the caller/queue can complete, retry, or pause for reauth.
     */
    Task<AutonomoTurnResult> RunTurnAsync(
        string autonomoId,
        IReadOnlyList<IncomingTurnEvent> events,
        CancellationToken cancellationToken = default);
}

public enum TurnOutcomeReason
{
    None,
    AutonomoNotFound,
    AutonomoPaused,
    AutonomoStopped,
    ConnectionNotFound,
    ConnectionDisabled,
    ConnectionNeedsReauth,
    RuntimeError
}

public sealed record AutonomoTurnResult(
    TurnOutcomeStatus Status,
    AutonomoTurn? Turn = null,
    string? Error = null,
    string? ExpiredConnectionId = null,
    TurnOutcomeReason Reason = TurnOutcomeReason.None);
