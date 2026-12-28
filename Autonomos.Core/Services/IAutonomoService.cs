namespace Autonomos.Core;

/// <summary>
/// Core owner-scoped service for managing Autonomos.
/// Every method requires a verified <c>ownerId</c> from the auth/transport gate.
/// </summary>
public interface IAutonomoService
{
    /*
     * Planned flow:
     * 1. Verify every ConnectionId in req belongs to ownerId.
     * 2. Create Autonomo record (Status = Active) and save to storage.
     * 3. Start / attach listeners for req.Connectors and req.UserChannelConnectionIds.
     * 4. If req.RunInitialTurn is true, enqueue initial AutonomoCreated event.
     * 5. Return AutonomoDto.
     */
    Task<AutonomoDto> CreateAsync(
        string ownerId,
        CreateAutonomoRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the Autonomo with <paramref name="autonomoId"/> if it exists and belongs to
    /// <paramref name="ownerId"/>; otherwise <c>null</c>.
    /// </summary>
    Task<AutonomoDto?> GetAsync(
        string ownerId,
        string autonomoId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all Autonomos belonging to <paramref name="ownerId"/>.
    /// </summary>
    Task<IReadOnlyList<AutonomoDto>> ListAsync(
        string ownerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing Autonomo. Any <c>null</c> field on <paramref name="request"/>
    /// keeps its current value. Also reconciles connector / user-channel listeners when attachments change.
    /// </summary>
    Task<AutonomoDto> UpdateAsync(
        string ownerId,
        string autonomoId,
        UpdateAutonomoRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes an Autonomo's lifecycle status (<see cref="AutonomoStatus.Active"/>,
    /// <see cref="AutonomoStatus.Paused"/>, or <see cref="AutonomoStatus.Stopped"/>).
    /// </summary>
    Task<AutonomoDto> SetStatusAsync(
        string ownerId,
        string autonomoId,
        AutonomoStatus status,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an Autonomo along with its memory and chat history, stopping any pending work.
    /// </summary>
    Task DeleteAsync(
        string ownerId,
        string autonomoId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Unified entry point for owner messages arriving from Web UI, AgentBridge, or a linked external
    /// channel (e.g. Telegram). Persists the <see cref="ChatMessage"/>, syncs it to the owner's other
    /// active channels, and enqueues a <see cref="TrustRole.Owner"/> event to trigger a turn.
    /// </summary>
    Task<ChatMessage> SendOwnerMessageAsync(
        string ownerId,
        string autonomoId,
        SendOwnerMessageRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns recent messages from the owner-facing conversation thread for this Autonomo,
    /// ordered chronologically (supports cursor pagination via <paramref name="beforeUtc"/>).
    /// </summary>
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        string ownerId,
        string autonomoId,
        int limit = 50,
        DateTimeOffset? beforeUtc = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the Autonomo's rolling summary and recent turn history for the activity/history panel.
    /// </summary>
    Task<AutonomoMemory> GetMemoryAsync(
        string ownerId,
        string autonomoId,
        CancellationToken cancellationToken = default);
}

public sealed record CreateAutonomoRequest(
    string Name,
    string Instruction,
    IReadOnlyList<ConnectorSelection> Connectors,
    IReadOnlyList<string> UserChannelConnectionIds,
    bool RunInitialTurn = false);

public sealed record UpdateAutonomoRequest(
    string? Name = null,
    string? Instruction = null,
    IReadOnlyList<ConnectorSelection>? Connectors = null,
    IReadOnlyList<string>? UserChannelConnectionIds = null);

public sealed record SendOwnerMessageRequest(
    string Text,
    string SourceChannelId,
    string? ExternalMessageId = null);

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
