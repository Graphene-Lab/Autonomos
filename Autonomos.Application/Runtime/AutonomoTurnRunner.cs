using Autonomos.Core;
using Autonomos.Core.Storage;

namespace Autonomos.Application.Runtime;

/// <summary>
/// Orchestrates a single wake-up turn for an Autonomo: loads its definition, rolling memory,
/// recent owner chat, and attached connection credentials, runs <see cref="IAgentRuntime"/>,
/// records the <see cref="ActivityKind.TurnOutcome"/>, and compacts memory at threshold.
/// </summary>
public sealed class AutonomoTurnRunner : IAutonomoTurnRunner
{
    private readonly IAutonomoStore _autonomoStore;
    private readonly IAutonomoMemoryStore _memoryStore;
    private readonly IConnectionStore _connectionStore;
    private readonly IActivityStore _activityStore;
    private readonly IAgentRuntime _agentRuntime;
    private readonly IReadOnlyDictionary<string, IConnector> _connectorsByProvider;
    private readonly AutonomoTurnOptions _options;
    private readonly TimeProvider _timeProvider;

    public AutonomoTurnRunner(
        IAutonomoStore autonomoStore,
        IAutonomoMemoryStore memoryStore,
        IConnectionStore connectionStore,
        IActivityStore activityStore,
        IAgentRuntime agentRuntime,
        IEnumerable<IConnector> connectors,
        AutonomoTurnOptions? options = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(autonomoStore);
        ArgumentNullException.ThrowIfNull(memoryStore);
        ArgumentNullException.ThrowIfNull(connectionStore);
        ArgumentNullException.ThrowIfNull(activityStore);
        ArgumentNullException.ThrowIfNull(agentRuntime);
        ArgumentNullException.ThrowIfNull(connectors);

        _options = options ?? new AutonomoTurnOptions();
        ValidateOptions(_options);

        _autonomoStore = autonomoStore;
        _memoryStore = memoryStore;
        _connectionStore = connectionStore;
        _activityStore = activityStore;
        _agentRuntime = agentRuntime;
        _connectorsByProvider = connectors.ToDictionary(
            c => c.ProviderId,
            StringComparer.OrdinalIgnoreCase);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<AutonomoTurnResult> RunTurnAsync(
        string autonomoId,
        IReadOnlyList<IncomingTurnEvent> events,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(autonomoId);
        ArgumentNullException.ThrowIfNull(events);

        if (events.Count == 0)
        {
            throw new ArgumentException("At least one incoming event is required to run a turn.", nameof(events));
        }

        var autonomo = await _autonomoStore.GetByIdAsync(autonomoId, cancellationToken);
        if (autonomo is null)
        {
            return new AutonomoTurnResult(
                TurnOutcomeStatus.Skipped,
                Error: $"Autonomo '{autonomoId}' was not found.",
                Reason: TurnOutcomeReason.AutonomoNotFound);
        }

        if (autonomo.Status != AutonomoStatus.Active)
        {
            var reason = autonomo.Status == AutonomoStatus.Paused
                ? TurnOutcomeReason.AutonomoPaused
                : TurnOutcomeReason.AutonomoStopped;

            return new AutonomoTurnResult(
                TurnOutcomeStatus.Skipped,
                Error: $"Autonomo '{autonomoId}' is not active (status: {autonomo.Status}).",
                Reason: reason);
        }

        var (turnConnections, enabledToolNames, connectionError) =
            await ResolveConnectionsAndToolsAsync(autonomo, events, cancellationToken);

        if (connectionError is not null)
        {
            return connectionError;
        }

        var loadedMemory = await _memoryStore.GetAsync(autonomoId, cancellationToken);
        var memory = new AutonomoMemory
        {
            AutonomoId = autonomoId,
            RollingSummary = loadedMemory?.RollingSummary ?? string.Empty,
            RecentTurns = loadedMemory is not null ? [.. loadedMemory.RecentTurns] : [],
            UpdatedAtUtc = loadedMemory?.UpdatedAtUtc ?? default
        };

        var recentChatMessages = await GetRecentChatMessagesAsync(autonomoId, cancellationToken);

        var request = new AgentTurnRequest(
            AutonomoId: autonomo.Id,
            OwnerId: autonomo.OwnerId,
            Instruction: autonomo.Instruction,
            RollingSummary: memory.RollingSummary,
            RecentTurns: [.. memory.RecentTurns],
            RecentChatMessages: recentChatMessages,
            IncomingEvents: events,
            EnabledToolNames: enabledToolNames,
            Connections: turnConnections);

        var runtimeResult = await _agentRuntime.ExecuteTurnAsync(request, cancellationToken);
        if (runtimeResult.Status != TurnOutcomeStatus.Succeeded)
        {
            var reason = runtimeResult.Status == TurnOutcomeStatus.ConnectionNeedsReauth
                ? TurnOutcomeReason.ConnectionNeedsReauth
                : TurnOutcomeReason.RuntimeError;

            return new AutonomoTurnResult(
                runtimeResult.Status,
                Error: runtimeResult.Error,
                ExpiredConnectionId: runtimeResult.ExpiredConnectionId,
                Reason: reason);
        }

        var completedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var turnId = Guid.NewGuid().ToString("N");

        var turn = new AutonomoTurn
        {
            TurnId = turnId,
            Events = events.Select(e => new TurnEvent
            {
                EventId = e.EventId,
                Source = e.Source,
                TrustRole = e.TrustRole,
                Summary = e.Summary,
                TimestampUtc = e.TimestampUtc.UtcDateTime
            }).ToList(),
            Actions = [.. runtimeResult.Actions],
            AgentNote = runtimeResult.AgentNote,
            NotifiedUser = runtimeResult.NotifiedUser,
            CompletedAtUtc = completedAtUtc
        };

        await _activityStore.AppendAsync(
            new ActivityEntry
            {
                Id = turnId,
                AutonomoId = autonomo.Id,
                OwnerId = autonomo.OwnerId,
                Kind = ActivityKind.TurnOutcome,
                TimestampUtc = completedAtUtc,
                Turn = turn
            },
            cancellationToken);

        memory.RecentTurns.Add(turn);
        memory.UpdatedAtUtc = completedAtUtc;
        await _memoryStore.SaveAsync(memory, cancellationToken);

        if (memory.RecentTurns.Count >= _options.CompactionThreshold)
        {
            await TryCompactMemoryAsync(memory, cancellationToken);
        }

        return new AutonomoTurnResult(TurnOutcomeStatus.Succeeded, Turn: turn);
    }

    private async Task<(List<TurnConnection> Connections, List<string> ToolNames, AutonomoTurnResult? Error)>
        ResolveConnectionsAndToolsAsync(
            Autonomo autonomo,
            IReadOnlyList<IncomingTurnEvent> events,
            CancellationToken cancellationToken)
    {
        var ownerOnlyTools = _options.OwnerOnlyToolNames ?? AutonomoTurnOptions.DefaultOwnerOnlyTools;
        var isOwnerOnlyBatch = events.All(e => e.TrustRole == TrustRole.Owner);

        var connections = new List<TurnConnection>(autonomo.Connectors.Count);
        var toolNames = new List<string>(_options.BuiltInToolNames ?? AutonomoTurnOptions.DefaultBuiltInTools);

        if (isOwnerOnlyBatch)
        {
            toolNames.AddRange(ownerOnlyTools);
        }

        foreach (var selection in autonomo.Connectors)
        {
            var connection = await _connectionStore.GetByIdAsync(selection.ConnectionId, cancellationToken);
            if (connection is null)
            {
                return (connections, toolNames, new AutonomoTurnResult(
                    TurnOutcomeStatus.PermanentError,
                    Error: $"Connection '{selection.ConnectionId}' attached to Autonomo '{autonomo.Id}' was not found.",
                    Reason: TurnOutcomeReason.ConnectionNotFound));
            }

            if (!string.Equals(connection.OwnerId, autonomo.OwnerId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Security invariant violated: connection '{connection.Id}' does not belong to Autonomo owner '{autonomo.OwnerId}'.");
            }

            if (connection.Status == ConnectionStatus.NeedsReauth)
            {
                return (connections, toolNames, new AutonomoTurnResult(
                    TurnOutcomeStatus.ConnectionNeedsReauth,
                    Error: $"Connection '{connection.Id}' ({connection.ProviderId}) requires re-authentication.",
                    ExpiredConnectionId: connection.Id,
                    Reason: TurnOutcomeReason.ConnectionNeedsReauth));
            }

            if (connection.Status != ConnectionStatus.Active)
            {
                return (connections, toolNames, new AutonomoTurnResult(
                    TurnOutcomeStatus.PermanentError,
                    Error: $"Connection '{connection.Id}' ({connection.ProviderId}) is {connection.Status}.",
                    Reason: TurnOutcomeReason.ConnectionDisabled));
            }

            if (!_connectorsByProvider.TryGetValue(connection.ProviderId, out var connector))
            {
                throw new InvalidOperationException(
                    $"Server misconfiguration: no IConnector provider registered for '{connection.ProviderId}' (connection '{connection.Id}').");
            }

            connections.Add(new TurnConnection(
                connection.Id,
                connection.ProviderId,
                connection.Credentials,
                selection.Scope));

            toolNames.AddRange(connector.AgentToolNames);
        }

        var restrictedTools = isOwnerOnlyBatch
            ? null
            : new HashSet<string>(
                ownerOnlyTools.Where(name => !string.IsNullOrWhiteSpace(name)),
                StringComparer.OrdinalIgnoreCase);

        var distinctTools = toolNames
            .Where(name => !string.IsNullOrWhiteSpace(name) && (restrictedTools is null || !restrictedTools.Contains(name)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return (connections, distinctTools, null);
    }

    private async Task<IReadOnlyList<ChatMessage>> GetRecentChatMessagesAsync(
        string autonomoId,
        CancellationToken cancellationToken)
    {
        if (_options.RecentChatMessageLimit <= 0)
        {
            return [];
        }

        var entries = await _activityStore.GetAsync(
            autonomoId,
            new ActivityQuery(Kind: ActivityKind.ChatMessage, Limit: _options.RecentChatMessageLimit),
            cancellationToken);

        return entries
            .Where(e => e.Chat is not null)
            .Select(e => e.Chat!)
            .ToList();
    }

    private async Task TryCompactMemoryAsync(
        AutonomoMemory memory,
        CancellationToken cancellationToken)
    {
        var foldCount = memory.RecentTurns.Count - _options.TurnsToKeepVerbatim;
        var turnsToFold = memory.RecentTurns.GetRange(0, foldCount);
        try
        {
            var updatedSummary = await _agentRuntime.SummarizeTurnsAsync(
                memory.RollingSummary,
                turnsToFold,
                cancellationToken);

            if (string.IsNullOrWhiteSpace(updatedSummary))
            {
                return;
            }

            memory.RollingSummary = updatedSummary;
            memory.RecentTurns = memory.RecentTurns.GetRange(foldCount, _options.TurnsToKeepVerbatim);
            memory.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

            await _memoryStore.SaveAsync(memory, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Uncompacted memory is already persisted; keep it so a transient summarizer failure
            // never retries an already-executed turn. The next turn will retry compaction.
        }
    }

    private static void ValidateOptions(AutonomoTurnOptions options)
    {
        if (options.CompactionThreshold <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "CompactionThreshold must be positive.");
        }

        if (options.TurnsToKeepVerbatim < 0 || options.TurnsToKeepVerbatim >= options.CompactionThreshold)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "TurnsToKeepVerbatim must be non-negative and less than CompactionThreshold.");
        }

        if (options.RecentChatMessageLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "RecentChatMessageLimit must be non-negative.");
        }
    }
}

/// <summary>
/// Configuration defaults for <see cref="AutonomoTurnRunner"/>.
/// </summary>
public sealed record AutonomoTurnOptions(
    int CompactionThreshold = 25,
    int TurnsToKeepVerbatim = 5,
    int RecentChatMessageLimit = 20,
    IReadOnlyList<string>? BuiltInToolNames = null,
    IReadOnlyList<string>? OwnerOnlyToolNames = null)
{
    public static readonly IReadOnlyList<string> DefaultBuiltInTools =
    [
        AutonomoBuiltInTools.NotifyUser,
        AutonomoBuiltInTools.GetEvent,
        AutonomoBuiltInTools.ScheduleWakeup
    ];

    public static readonly IReadOnlyList<string> DefaultOwnerOnlyTools =
    [
        AutonomoBuiltInTools.UpdateInstruction
    ];
}
