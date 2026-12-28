namespace Autonomos.Core;

/// <summary>
/// Persisted entity representing a single Autonomo definition and lifecycle state.
/// Kept as a simple POCO (parameterless constructor + public get/set) for clean serialization in SecureStorage.
/// </summary>
public sealed class Autonomo
{
    public string Id { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Plain-language role instructions given by the owner.
    /// </summary>
    public string Instruction { get; set; } = string.Empty;

    /// <summary>
    /// External apps/machines this Autonomo listens to and acts on (e.g. ClickUp, Jira, Odoo).
    /// </summary>
    public List<ConnectorSelection> Connectors { get; set; } = [];

    /// <summary>
    /// Additional user channels where this Autonomo notifies/receives replies from its owner (e.g. Telegram).
    /// (Web UI / AgentBridge thread is always available by OwnerId + AutonomoId.)
    /// </summary>
    public List<string> UserChannelConnectionIds { get; set; } = [];

    public AutonomoStatus Status { get; set; } = AutonomoStatus.Active;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
