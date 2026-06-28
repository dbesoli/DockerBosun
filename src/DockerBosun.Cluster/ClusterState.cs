using System;
using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Tracks peer liveness and computes roles. Thread-affinity is the caller's concern;
    /// all time is passed in so the logic is pure and testable.</summary>
    public sealed class ClusterState
    {
        private readonly string _selfNodeId;
        private readonly int _selfPriority;
        private readonly TimeSpan _livenessWindow;
        private readonly object _gate = new object();
        private readonly Dictionary<string, DateTimeOffset> _lastSeen = new Dictionary<string, DateTimeOffset>();
        private IReadOnlyList<PeerEntry> _peers;

        public ClusterState(string selfNodeId, int selfPriority, IReadOnlyList<PeerEntry> peers, TimeSpan livenessWindow)
        {
            _selfNodeId = selfNodeId;
            _selfPriority = selfPriority;
            _peers = peers;
            _livenessWindow = livenessWindow;
        }

        public void RecordHeartbeat(string nodeId, DateTimeOffset at)
        {
            lock (_gate)
            {
                _lastSeen[nodeId] = at;
            }
        }

        public void SetPeers(IReadOnlyList<PeerEntry> peers)
        {
            lock (_gate)
            {
                _peers = peers;
            }
        }

        public ClusterSnapshot Snapshot(DateTimeOffset now)
        {
            lock (_gate)
            {
                List<NodeView> views = new List<NodeView>();

                bool selfAlive = true;
                views.Add(BuildView(_selfNodeId, "self", 0, _selfPriority, selfAlive));

                foreach (PeerEntry peer in _peers)
                {
                    if (peer.NodeId == _selfNodeId)
                    {
                        continue;
                    }

                    bool alive = _lastSeen.TryGetValue(peer.NodeId, out DateTimeOffset seen)
                        && (now - seen) <= _livenessWindow;
                    views.Add(BuildView(peer.NodeId, peer.Host, peer.Port, peer.Priority, alive));
                }

                string leaderId = LeaderElection.SelectLeaderId(views);
                List<NodeView> withRoles = views
                    .Select(v => v with { Role = v.NodeId == leaderId ? NodeRole.Leader : NodeRole.Follower })
                    .ToList();

                return new ClusterSnapshot { LeaderId = leaderId, Nodes = withRoles };
            }
        }

        public bool IsLeader(DateTimeOffset now)
        {
            return Snapshot(now).LeaderId == _selfNodeId;
        }

        private static NodeView BuildView(string id, string host, int port, int priority, bool alive)
        {
            return new NodeView
            {
                NodeId = id,
                Host = host,
                Port = port,
                Priority = priority,
                IsAlive = alive,
                Role = NodeRole.Follower
            };
        }
    }
}
