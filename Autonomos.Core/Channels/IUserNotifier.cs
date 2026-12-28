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
    /// Delivers a chat message to the owner on this channel.
    /// </summary>
    Task SendAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Who originated a <see cref="ChatMessage"/> in the owner-facing conversation thread.
/// </summary>
public enum ChatMessageSender
{
    /// <summary>Message sent by the owner via Web UI, AgentBridge, or a linked channel like Telegram.</summary>
    Owner,

    /// <summary>Message sent by the Autonomo LLM via <c>NotifyUserTool</c>.</summary>
    Autonomo,

    /// <summary>Notice posted directly by AutonomoServer without invoking the LLM (e.g. expired token or rate-limit warning).</summary>
    System
}

/// <summary>
/// Display and routing hint for a <see cref="ChatMessage"/> across UI and notification channels.
/// </summary>
public enum ChatMessageKind
{
    /// <summary>Regular conversation message or routine report.</summary>
    Normal,

    /// <summary>The Autonomo is asking for the owner's decision, approval, or input (can be badged/highlighted in UI).</summary>
    ActionNeeded,

    /// <summary>Server-level warning or error banner (e.g. connection needs re-authentication, circuit breaker tripped).</summary>
    SystemAlert
}

/// <summary>
/// One message in an Autonomo's owner-facing conversation thread (Autonomo notifications,
/// owner replies synced across devices, or server alerts such as expired credentials).
/// </summary>
public sealed record ChatMessage(
    string MessageId,
    string AutonomoId,
    string AutonomoName,
    string OwnerId,
    ChatMessageSender Sender,
    ChatMessageKind Kind,
    string Text,
    DateTimeOffset TimestampUtc,
    string? SourceChannelId = null,
    string? ConnectionId = null);
