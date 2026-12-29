namespace Autonomos.Application.Queue;

/// <summary>
/// Background pull worker loop that leases due event batches from <c>IEventQueue</c>,
/// executes turns via <c>IAutonomoTurnRunner</c>, and settles completion, retry, or reauth parking.
/// </summary>
public sealed class AutonomoWorker
{
    public Task RunAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
