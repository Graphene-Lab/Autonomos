using Autonomos.Core;

namespace Autonomos.Application.Channels;

/// <summary>
/// Persists owner-facing <see cref="ChatMessage"/>s to the activity store and fans them out
/// to the owner's active <see cref="IUserNotifier"/> channels (Web SSE, AgentBridge, Telegram, etc.).
/// </summary>
public sealed class UserNotificationService
{
    public Task NotifyAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
