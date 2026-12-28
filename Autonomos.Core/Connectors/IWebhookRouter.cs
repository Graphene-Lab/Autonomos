namespace Autonomos.Core;

/// <summary>
/// In-memory routing table bridging AutonomoServer's single HTTP webhook endpoint
/// (<c>POST /connectors/{providerId}/{connectionId}</c>) to active webhook-based listeners.
/// </summary>
public interface IWebhookRouter
{
    /// <summary>
    /// Builds the public callback URL registered with the external provider,
    /// e.g. <c>https://host/connectors/{providerId}/{connectionId}</c>.
    /// </summary>
    string GetCallbackUrl(string providerId, string connectionId);

    /// <summary>
    /// Registers an in-memory HTTP handler for <c>(providerId, connectionId)</c> during
    /// <see cref="IConnectorListener.StartAsync"/>. Dispose the returned handle in <see cref="IConnectorListener.StopAsync"/>.
    /// </summary>
    IDisposable RegisterHandler(
        string providerId,
        string connectionId,
        Func<WebhookRequest, CancellationToken, Task<WebhookResponse>> handler);
}

public sealed record WebhookRequest(
    IReadOnlyDictionary<string, string> Headers,
    ReadOnlyMemory<byte> Body);

public sealed record WebhookResponse(
    int StatusCode,
    string? Body = null)
{
    public static WebhookResponse Ok(string? body = null) => new(200, body);

    public static WebhookResponse Unauthorized(string? body = null) => new(401, body);
}
