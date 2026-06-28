using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Watches local Docker events, filters + debounces them, and routes them to Telegram:
    /// directly when this node is the leader, otherwise via the leader's /notify RPC.</summary>
    public sealed class EventMonitor : BackgroundService
    {
        private static readonly TimeSpan DebounceWindow = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(10);

        private readonly IDockerEventSource _source;
        private readonly IClusterView _cluster;
        private readonly NodeIdentity _identity;
        private readonly IConfigStore _configStore;
        private readonly IClock _clock;
        private readonly IRpcClient _rpc;
        private readonly ITelegramGateway _gateway;
        private readonly ILogger<EventMonitor> _logger;
        private readonly EventDebouncer _debouncer = new EventDebouncer();

        public EventMonitor(
            IDockerEventSource source,
            IClusterView cluster,
            NodeIdentity identity,
            IConfigStore configStore,
            IClock clock,
            IRpcClient rpc,
            ITelegramGateway gateway,
            ILogger<EventMonitor> logger)
        {
            _source = source;
            _cluster = cluster;
            _identity = identity;
            _configStore = configStore;
            _clock = clock;
            _rpc = rpc;
            _gateway = gateway;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Event monitor started for node {NodeId}.", _identity.NodeId);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await _source.WatchAsync(containerEvent => HandleEventAsync(containerEvent, stoppingToken), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Docker event stream dropped; reconnecting.");
                    try
                    {
                        await Task.Delay(ReconnectDelay, stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        }

        private async Task HandleEventAsync(ContainerEvent containerEvent, CancellationToken ct)
        {
            try
            {
                EventsConfig config = _configStore.Load().Events;
                if (!EventFilter.ShouldNotify(containerEvent.Action, containerEvent.ContainerName, config))
                {
                    return;
                }

                string key = containerEvent.ContainerName + "|" + containerEvent.Action;
                if (!_debouncer.Allow(key, _clock.UtcNow, DebounceWindow))
                {
                    return;
                }

                ClusterSnapshot snapshot = _cluster.Current();
                if (snapshot.LeaderId == _identity.NodeId)
                {
                    await _gateway.SendTextAsync(_identity.AllowedUserId, MessageFormatter.FormatEvent(containerEvent), null, ct);
                    return;
                }

                NodeView? leader = snapshot.Nodes.FirstOrDefault(node => node.NodeId == snapshot.LeaderId);
                if (leader is null || snapshot.LeaderId.Length == 0)
                {
                    _logger.LogDebug("No leader to deliver event {Action} {Container}.", containerEvent.Action, containerEvent.ContainerName);
                    return;
                }

                PeerEntry peer = new PeerEntry
                {
                    NodeId = leader.NodeId,
                    Host = leader.Host,
                    Port = leader.Port,
                    Priority = leader.Priority
                };
                await _rpc.NotifyAsync(peer, RpcMappers.ToMessage(containerEvent), ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle event {Action} {Container}.", containerEvent.Action, containerEvent.ContainerName);
            }
        }
    }
}
