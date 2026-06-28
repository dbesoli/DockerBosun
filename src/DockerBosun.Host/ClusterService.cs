using System;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Sends periodic heartbeats to peers, feeds liveness into <see cref="ClusterState"/>,
    /// and exposes the current cluster view.</summary>
    public sealed class ClusterService : BackgroundService, IClusterView
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

        private readonly ClusterState _state;
        private readonly IClock _clock;
        private readonly IRpcClient _rpc;
        private readonly NodeIdentity _identity;
        private readonly ILogger<ClusterService> _logger;

        public ClusterService(
            ClusterState state,
            IClock clock,
            IRpcClient rpc,
            NodeIdentity identity,
            ILogger<ClusterService> logger)
        {
            _state = state;
            _clock = clock;
            _rpc = rpc;
            _identity = identity;
            _logger = logger;
        }

        public ClusterSnapshot Current()
        {
            return _state.Snapshot(_clock.UtcNow);
        }

        public bool IsLeader
        {
            get { return _state.IsLeader(_clock.UtcNow); }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Cluster heartbeat loop started for node {NodeId}.", _identity.NodeId);
            while (!stoppingToken.IsCancellationRequested)
            {
                await BeatAsync(stoppingToken);
                try
                {
                    await Task.Delay(Interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task BeatAsync(CancellationToken ct)
        {
            ClusterSnapshot snapshot = _state.Snapshot(_clock.UtcNow);
            HeartbeatMessage self = new HeartbeatMessage
            {
                NodeId = _identity.NodeId,
                Priority = _identity.Priority,
                LeaderId = snapshot.LeaderId
            };

            foreach (NodeView node in snapshot.Nodes)
            {
                if (node.NodeId == _identity.NodeId)
                {
                    continue;
                }

                PeerEntry peer = new PeerEntry
                {
                    NodeId = node.NodeId,
                    Host = node.Host,
                    Port = node.Port,
                    Priority = node.Priority
                };

                try
                {
                    await _rpc.SendHeartbeatAsync(peer, self, ct);
                    // Liveness is recorded server-side when the peer's RpcServer receives our
                    // incoming beat (via RecordHeartbeat in the /heartbeat handler). We do NOT
                    // record it here from outbound success, which would conflate "RPC answered"
                    // with "live cluster member" and widen the dual-leader window.
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Heartbeat to {NodeId} failed.", node.NodeId);
                }
            }
        }
    }
}
