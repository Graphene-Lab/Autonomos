using Autonomos.Core;

namespace Autonomos.Application.Services;

/// <summary>
/// Application service managing account-level connections, credential verification,
/// re-authentication, and listener lifecycle.
/// </summary>
public sealed class ConnectionService : IConnectionService
{
    public Task<ConnectionDto> CreateAsync(
        string ownerId,
        CreateConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<ConnectionDto?> GetAsync(
        string ownerId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<ConnectionDto>> ListAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<ConnectionDto> ReconnectAsync(
        string ownerId,
        string connectionId,
        IReadOnlyDictionary<string, string> updatedCredentials,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeleteAsync(
        string ownerId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
