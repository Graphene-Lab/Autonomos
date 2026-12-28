namespace Autonomos.Core;

public enum ConnectionStatus
{
    Active,
    NeedsReauth,
    Disabled
}

/// <summary>
/// Persisted account-level connection to an external app or user channel (owned by <see cref="OwnerId"/>).
/// One Connection can be shared by multiple Autonomos. Stored encrypted in AES-256 SecureStorage.
/// </summary>
public sealed class Connection
{
    public string Id { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    /// <summary>
    /// Matches <see cref="IConnector.ProviderId"/> (e.g. "clickup", "email", "odoo", "telegram").
    /// </summary>
    public string ProviderId { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// External workspace/account identifier (e.g. ClickUp team_id).
    /// </summary>
    public string ExternalAccountId { get; set; } = string.Empty;

    /// <summary>
    /// Authenticated external user/bot ID (used to ignore our own outbound actions / echo loops).
    /// </summary>
    public string ExternalActorId { get; set; } = string.Empty;

    /// <summary>
    /// Auth secrets (e.g. accessToken, refreshToken, apiKey). Never passed into LLM prompts.
    /// </summary>
    public Dictionary<string, string> Credentials { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Persisted listener state (e.g. externalWebhookId, signingSecret, lastCursor).
    /// </summary>
    public Dictionary<string, string> State { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public ConnectionStatus Status { get; set; } = ConnectionStatus.Active;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
