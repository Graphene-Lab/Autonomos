using Autonomos.Core;

namespace Autonomos.Application.Services;

/// <summary>
/// Application service implementing Autonomo CRUD, lifecycle, owner messaging, and history queries.
/// </summary>
public sealed class AutonomoService : IAutonomoService
{
    public Task<AutonomoDto> CreateAsync(
        string ownerId,
        CreateAutonomoRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<AutonomoDto?> GetAsync(
        string ownerId,
        string autonomoId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<AutonomoDto>> ListAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<AutonomoDto> UpdateAsync(
        string ownerId,
        string autonomoId,
        UpdateAutonomoRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<AutonomoDto> SetStatusAsync(
        string ownerId,
        string autonomoId,
        AutonomoStatus status,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeleteAsync(
        string ownerId,
        string autonomoId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<ChatMessage> SendOwnerMessageAsync(
        string ownerId,
        string autonomoId,
        SendOwnerMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        string ownerId,
        string autonomoId,
        int limit = 50,
        DateTimeOffset? beforeUtc = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<AutonomoMemory> GetMemoryAsync(
        string ownerId,
        string autonomoId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
