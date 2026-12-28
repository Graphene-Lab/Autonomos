namespace Autonomos.Core.Storage;

/// <summary>
/// Storage port for persisting <see cref="Autonomo"/> definitions and lifecycle state.
/// Implementations may use SecureStorage, SQL/EF Core, JSON files, or in-memory dictionaries for tests.
/// </summary>
public interface IAutonomoStore
{
    /// <summary>
    /// Creates or updates an <see cref="Autonomo"/> record.
    /// </summary>
    Task SaveAsync(
        Autonomo autonomo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads an <see cref="Autonomo"/> by its ID, or <c>null</c> if not found.
    /// </summary>
    Task<Autonomo?> GetByIdAsync(
        string autonomoId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all Autonomos belonging to <paramref name="ownerId"/>.
    /// </summary>
    Task<IReadOnlyList<Autonomo>> ListByOwnerAsync(
        string ownerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all Autonomos referencing <paramref name="connectionId"/> (either in
    /// <see cref="Autonomo.Connectors"/> or <see cref="Autonomo.UserChannelConnectionIds"/>).
    /// Used for webhook fan-out on shared connections and validating connection deletion.
    /// </summary>
    Task<IReadOnlyList<Autonomo>> ListByConnectionAsync(
        string connectionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the <see cref="Autonomo"/> record with <paramref name="autonomoId"/>.
    /// </summary>
    Task DeleteAsync(
        string autonomoId,
        CancellationToken cancellationToken = default);
}
