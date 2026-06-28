using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Manages the live peer list with discovery (via heartbeat) and propagation to peers.</summary>
    public sealed class PeerManager : IPeerManager
    {
        private readonly NodeIdentity _identity;
        private readonly IRpcClient _rpc;
        private readonly IConfigStore _configStore;
        private readonly ClusterState _state;
        private readonly IClock _clock;
        private readonly ILogger<PeerManager> _logger;

        public PeerManager(
            NodeIdentity identity,
            IRpcClient rpc,
            IConfigStore configStore,
            ClusterState state,
            IClock clock,
            ILogger<PeerManager> logger)
        {
            _identity = identity;
            _rpc = rpc;
            _configStore = configStore;
            _state = state;
            _clock = clock;
            _logger = logger;
        }

        public async Task<string> AddPeerAsync(string host, int port, CancellationToken ct)
        {
            PeerEntry probe = new PeerEntry { NodeId = string.Empty, Host = host, Port = port, Priority = 0 };
            HeartbeatMessage self = new HeartbeatMessage
            {
                NodeId = _identity.NodeId,
                Priority = _identity.Priority,
                LeaderId = string.Empty
            };

            HeartbeatMessage reply = await _rpc.SendHeartbeatAsync(probe, self, ct);

            if (string.IsNullOrEmpty(reply.NodeId))
            {
                throw new System.InvalidOperationException("The peer did not return a node id.");
            }

            if (reply.NodeId == _identity.NodeId)
            {
                throw new System.InvalidOperationException("Cannot add this node as its own peer.");
            }

            PeerEntry discovered = new PeerEntry
            {
                NodeId = reply.NodeId,
                Host = host,
                Port = port,
                Priority = reply.Priority
            };

            ClusterFile file = _configStore.Load();
            List<PeerEntry> merged = PeerListOps.Add(file.Peers, discovered);
            file.Peers = merged;
            _configStore.Save(file);
            _state.SetPeers(merged);

            await PropagateAsync(merged, ct);
            return discovered.NodeId;
        }

        public async Task RemovePeerAsync(string nodeId, CancellationToken ct)
        {
            ClusterFile file = _configStore.Load();
            List<PeerEntry> merged = PeerListOps.Remove(file.Peers, nodeId);
            file.Peers = merged;
            _configStore.Save(file);
            _state.SetPeers(merged);

            await PropagateAsync(merged, ct);
        }

        public IReadOnlyList<PeerEntry> Peers()
        {
            return _configStore.Load().Peers;
        }

        private async Task PropagateAsync(IReadOnlyList<PeerEntry> peers, CancellationToken ct)
        {
            PeersMessage message = RpcMappers.ToMessage(peers);
            ClusterSnapshot snapshot = _state.Snapshot(_clock.UtcNow);
            foreach (NodeView node in snapshot.Nodes)
            {
                if (node.NodeId == _identity.NodeId || !node.IsAlive)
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
                    await _rpc.SendPeersAsync(peer, message, ct);
                }
                catch (System.Exception ex)
                {
                    _logger.LogDebug(ex, "Peer-list propagation to {NodeId} failed.", node.NodeId);
                }
            }
        }
    }
}
