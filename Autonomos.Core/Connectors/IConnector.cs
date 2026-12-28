namespace Autonomos.Core;

/// <summary>
/// Stateless adapter for an external app or device (e.g. ClickUp, Email, Odoo, IoT over RouterServer).
/// Outbound actions are executed by AIOrchestrator tools (<see cref="AgentToolNames"/>);
/// inbound events (whether via webhook, cursor poll, IMAP IDLE, or Router stream) are handled by
/// the listener returned from <see cref="CreateListener"/>.
/// </summary>
public interface IConnector
{
    /// <summary>
    /// Stable lowercase identifier, e.g. "clickup", "email", "odoo", "iot-router".
    /// </summary>
    string ProviderId { get; }

    /// <summary>
    /// Human-readable name for UI, e.g. "ClickUp", "Email (IMAP/SMTP)".
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// AIOrchestrator tool class names enabled when this connector is attached to an Autonomo
    /// (e.g. ["ClickUpTool"]). Empty for listen-only sources.
    /// </summary>
    IReadOnlyList<string> AgentToolNames { get; }

    /// <summary>
    /// Called once when the owner connects their account to verify credentials and retrieve
    /// external account/user IDs (used for routing and self-echo filtering).
    /// </summary>
    Task<ConnectionIdentity> VerifyConnectionAsync(
        IReadOnlyDictionary<string, string> credentials,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a listener bound to the given connection context.
    /// </summary>
    IConnectorListener CreateListener(IConnectionContext connection);

    /// <summary>
    /// Checks whether an incoming event on a shared connection matches an Autonomo's
    /// optional <see cref="ConnectorSelection.Scope"/> filter (null/empty scope matches all).
    /// </summary>
    bool MatchesScope(IncomingConnectorEvent evt, string? scope);
}

/// <summary>
/// Manages inbound event listening for a single connection, split into two symmetric pairs:
/// <list type="bullet">
/// <item><see cref="RegisterAsync"/> / <see cref="UnregisterAsync"/>: one-time remote subscription or initial cursor baseline.</item>
/// <item><see cref="StartAsync"/> / <see cref="StopAsync"/>: local runtime listening on every server boot / shutdown.</item>
/// </list>
/// </summary>
public interface IConnectorListener : IAsyncDisposable
{
    /// <summary>
    /// One-time setup when the connection starts being watched (e.g. creates remote webhook
    /// or records initial watermark cursor in <see cref="IConnectionContext.State"/>).
    /// </summary>
    Task RegisterAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// One-time teardown when the connection is permanently removed (e.g. deletes remote webhook
    /// and clears saved listener state).
    /// </summary>
    Task UnregisterAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts local runtime listening (attaches local webhook route handler, starts poll timer,
    /// or opens stream) and invokes <paramref name="onEvent"/> for each incoming event.
    /// </summary>
    Task StartAsync(
        Func<IncomingConnectorEvent, CancellationToken, Task> onEvent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops local runtime listening without removing remote subscriptions.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Gives a listener controlled access to its connection's encrypted credentials
/// (including saving refreshed OAuth tokens) and persisted listener state (cursors, webhook IDs).
/// </summary>
public interface IConnectionContext
{
    string ConnectionId { get; }

    IReadOnlyDictionary<string, string> Credentials { get; }

    IReadOnlyDictionary<string, string> State { get; }

    Task UpdateCredentialsAsync(
        IReadOnlyDictionary<string, string> updatedCredentials,
        CancellationToken cancellationToken = default);

    Task UpdateStateAsync(
        IReadOnlyDictionary<string, string> updatedState,
        CancellationToken cancellationToken = default);
}

public sealed record ConnectionIdentity(
    string ExternalAccountId,
    string ExternalActorId,
    string? DisplayLabel = null);

public sealed record IncomingConnectorEvent(
    string ExternalEventId,
    string EventType,
    string Summary,
    string PayloadJson,
    string? ExternalActorId = null,
    string? Scope = null,
    DateTimeOffset? OccurredAtUtc = null);
