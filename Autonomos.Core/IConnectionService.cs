namespace Autonomos.Core;

/// <summary>
/// Core owner-scoped service for managing account-level <see cref="Connection"/>s
/// (both external <see cref="IConnector"/>s like ClickUp/Email/Odoo and linked
/// <see cref="IUserExternalChannel"/>s like Telegram).
/// Secrets never leave the server — all read/write methods return <see cref="ConnectionDto"/>.
/// </summary>
public interface IConnectionService
{
    /*
     * Planned flow:
     * 1. Resolve provider by request.ProviderId (IConnector or IUserExternalChannel).
     * 2. Verify credentials via VerifyConnectionAsync -> ConnectionIdentity.
     * 3. Save encrypted Connection (Status = Active) via IConnectionStore.
     * 4. Create listener -> RegisterAsync (remote webhook/cursor baseline) + StartAsync.
     * 5. Return ConnectionDto (without Credentials or State secrets).
     */
    Task<ConnectionDto> CreateAsync(
        string ownerId,
        CreateConnectionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the connection with <paramref name="connectionId"/> if it exists and belongs to
    /// <paramref name="ownerId"/>; otherwise <c>null</c>.
    /// </summary>
    Task<ConnectionDto?> GetAsync(
        string ownerId,
        string connectionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all connections belonging to <paramref name="ownerId"/>.
    /// </summary>
    Task<IReadOnlyList<ConnectionDto>> ListAsync(
        string ownerId,
        CancellationToken cancellationToken = default);

    /*
     * Planned flow:
     * 1. Verify connection exists and belongs to ownerId.
     * 2. Verify updatedCredentials via provider's VerifyConnectionAsync.
     * 3. Persist updated Credentials and flip Status back to Active.
     * 4. Restart listener and call IEventQueue.ResumeForConnectionAsync(connectionId)
     *    to unpark any WaitingForReauth events.
     */
    Task<ConnectionDto> ReconnectAsync(
        string ownerId,
        string connectionId,
        IReadOnlyDictionary<string, string> updatedCredentials,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops and unregisters the connection's remote listener/webhook and removes it from storage.
    /// Rejects deletion if any Autonomo still references <paramref name="connectionId"/>
    /// (the owner must detach it from those Autonomos first).
    /// </summary>
    Task DeleteAsync(
        string ownerId,
        string connectionId,
        CancellationToken cancellationToken = default);
}

public sealed record CreateConnectionRequest(
    string ProviderId,
    IReadOnlyDictionary<string, string> Credentials,
    string? DisplayName = null);

/// <summary>
/// Safe view of a <see cref="Connection"/> returned to clients — intentionally omits
/// <see cref="Connection.Credentials"/> and <see cref="Connection.State"/> secrets.
/// </summary>
public sealed record ConnectionDto(
    string Id,
    string OwnerId,
    string ProviderId,
    string DisplayName,
    string ExternalAccountId,
    ConnectionStatus Status,
    DateTimeOffset CreatedAtUtc);
