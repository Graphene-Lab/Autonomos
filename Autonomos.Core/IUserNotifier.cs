namespace Autonomos.Core;

/// <summary>
/// Outbound-only delivery port for pushing Autonomo messages, server alerts, and cross-channel
/// thread sync updates to the owner (e.g. Web UI SSE, AgentBridge over RouterServer, or Telegram).
/// Called by <c>NotifyUserTool</c> during agent turns as well as non-LLM server alerts.
/// </summary>
public interface IUserNotifier
{
    /// <summary>
    /// Stable lowercase channel identifier, e.g. "web", "agentbridge", "telegram".
    /// For connection-backed channels, matches <see cref="Connection.ProviderId"/>.
    /// </summary>
    string ChannelId { get; }

    /// <summary>
    /// Delivers a message to the owner on this channel.
    /// </summary>
    Task SendAsync(
        UserMessage message,
        CancellationToken cancellationToken = default);
}

public enum UserMessageSender
{
    Owner,
    Autonomo,
    System
}

public enum UserMessageKind
{
    Normal,
    ActionNeeded,
    SystemAlert
}

/// <summary>
/// Message in an Autonomo's owner-facing conversation thread (Autonomo notifications,
/// owner replies synced across devices, or server alerts such as expired credentials).
/// </summary>
public sealed record UserMessage(
    string MessageId,
    string AutonomoId,
    string AutonomoName,
    string OwnerId,
    UserMessageSender Sender,
    UserMessageKind Kind,
    string Text,
    DateTimeOffset TimestampUtc,
    string? SourceChannelId = null,
    string? ConnectionId = null);
