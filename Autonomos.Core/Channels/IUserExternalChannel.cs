namespace Autonomos.Core;

/// <summary>
/// Two-way user external channel linked via a per-owner <see cref="Connection"/>
/// (e.g. Telegram or WhatsApp as compared to our internal built-in channels like Web UI SSE,
/// AgentBridge): inherits outbound delivery from <see cref="IUserNotifier"/>
/// and adds credential verification plus an inbound listener for owner replies.
/// Built-in server channels (Web UI SSE, AgentBridge) only implement <see cref="IUserNotifier"/>.
/// </summary>
public interface IUserExternalChannel : IUserNotifier
{
    /// <summary>
    /// Human-readable name for UI, e.g. "Telegram", "WhatsApp".
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Verifies credentials when the owner links this channel and returns the external
    /// account/user identity (used to confirm inbound messages actually come from the owner).
    /// </summary>
    Task<ConnectionIdentity> VerifyConnectionAsync(
        IReadOnlyDictionary<string, string> credentials,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an inbound listener bound to the given connection context.
    /// </summary>
    IUserExternalChannelListener CreateListener(IConnectionContext connection);
}

/// <summary>
/// Manages inbound owner-reply listening for a linked external user channel,
/// mirroring the two-pair lifecycle of <see cref="IConnectorListener"/>:
/// <see cref="RegisterAsync"/>/<see cref="UnregisterAsync"/> once on setup/teardown, and
/// <see cref="StartAsync"/>/<see cref="StopAsync"/> on every server boot/shutdown.
/// </summary>
public interface IUserExternalChannelListener : IAsyncDisposable
{
    Task RegisterAsync(CancellationToken cancellationToken = default);

    Task UnregisterAsync(CancellationToken cancellationToken = default);

    Task StartAsync(
        Func<IncomingOwnerMessage, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Verified owner reply received from an external user channel (e.g. Telegram webhook),
/// forwarded into the server's owner-message entry point as <see cref="TrustRole.Owner"/>.
/// </summary>
public sealed record IncomingOwnerMessage(
    string ExternalMessageId,
    string Text,
    string? AutonomoId = null,
    string? ReplyToExternalMessageId = null,
    DateTimeOffset? OccurredAtUtc = null);
