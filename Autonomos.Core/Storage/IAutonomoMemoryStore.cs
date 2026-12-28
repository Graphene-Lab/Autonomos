namespace Autonomos.Core.Storage;

/// <summary>
/// Storage port for an Autonomo's bounded rolling working memory
/// (<see cref="AutonomoMemory.RollingSummary"/> + recent verbatim <see cref="AutonomoMemory.RecentTurns"/>).
/// Written exclusively by <see cref="IAutonomoTurnRunner"/> after each completed turn.
/// </summary>
public interface IAutonomoMemoryStore
{
    /// <summary>
    /// Loads the rolling memory for <paramref name="autonomoId"/>, or <c>null</c> if no turns have run yet.
    /// </summary>
    Task<AutonomoMemory?> GetAsync(
        string autonomoId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the updated rolling memory for an Autonomo.
    /// </summary>
    Task SaveAsync(
        AutonomoMemory memory,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the rolling memory for <paramref name="autonomoId"/> (used when deleting an Autonomo).
    /// </summary>
    Task DeleteAsync(
        string autonomoId,
        CancellationToken cancellationToken = default);
}
