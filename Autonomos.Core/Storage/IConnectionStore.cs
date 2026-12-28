namespace Autonomos.Core.Storage;

/// <summary>
/// Storage port for persisting encrypted account-level <see cref="Connection"/> records
/// (external app connectors and linked external user channels).
/// </summary>
public interface IConnectionStore
{
    /// <summary>
    /// Creates or updates a <see cref="Connection"/> (including refreshed OAuth tokens,
    /// listener cursors/webhook state, or status transitions such as <see cref="ConnectionStatus.NeedsReauth"/>).
    /// </summary>
    Task SaveAsync(
        Connection connection,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a <see cref="Connection"/> by its ID, or <c>null</c> if not found.
    /// </summary>
    Task<Connection?> GetByIdAsync(
        string connectionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all connections owned by <paramref name="ownerId"/>.
    /// </summary>
    Task<IReadOnlyList<Connection>> ListByOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all <see cref="ConnectionStatus.Active"/> connections across owners.
    /// Called on server startup to start inbound connector and external user-channel listeners.
    /// </summary>
    Task<IReadOnlyList<Connection>> ListActiveAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the <see cref="Connection"/> with <paramref name="connectionId"/>.
    /// </summary>
    Task DeleteAsync(
        string connectionId,
        CancellationToken cancellationToken = default);
}
