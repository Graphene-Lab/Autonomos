namespace Autonomos.Core;

/// <summary>
/// API 1: Creates a new Autonomo for a verified <c>ownerId</c>, persists it to storage,
/// starts/attaches any required connector listeners, and optionally enqueues an initial turn.
/// </summary>
public interface IAutonomoService
{
    /*
     * Planned flow:
     * 1. Verify every ConnectionId in req belongs to ownerId.
     * 2. Create Autonomo record (Status = Active) and save to SecureStorage.
     * 3. Start / attach listeners for req.Connectors and req.UserChannelConnectionIds.
     * 4. If req.RunInitialTurn is true, enqueue initial AutonomoCreated event.
     * 5. Return AutonomoDto.
     */
    Task<AutonomoDto> CreateAsync(
        string ownerId,
        CreateAutonomoRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record CreateAutonomoRequest(
    string Name,
    string Instruction,
    IReadOnlyList<ConnectorSelection> Connectors,
    IReadOnlyList<string> UserChannelConnectionIds,
    bool RunInitialTurn = false);

/// <summary>
/// Binds an existing account-level connection (e.g. a connected ClickUp workspace)
/// to this Autonomo, with an optional scope (e.g. specific Space/List ID).
/// </summary>
public sealed record ConnectorSelection(
    string ConnectionId,
    string? Scope = null);

public enum AutonomoStatus
{
    Active,
    Paused,
    Stopped
}

public sealed record AutonomoDto(
    string Id,
    string OwnerId,
    string Name,
    string Instruction,
    IReadOnlyList<ConnectorSelection> Connectors,
    IReadOnlyList<string> UserChannelConnectionIds,
    AutonomoStatus Status,
    DateTimeOffset CreatedAtUtc);
