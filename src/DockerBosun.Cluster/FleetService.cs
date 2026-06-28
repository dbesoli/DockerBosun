using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Aggregates and routes container operations across the fleet's nodes.</summary>
    public sealed class FleetService : IFleetService
    {
        private readonly string _selfNodeId;
        private readonly INodeClient _local;
        private readonly Func<PeerEntry, INodeClient> _remoteFactory;
        private readonly IClusterView _cluster;

        public FleetService(
            string selfNodeId,
            INodeClient localClient,
            Func<PeerEntry, INodeClient> remoteClientFactory,
            IClusterView clusterView)
        {
            _selfNodeId = selfNodeId;
            _local = localClient;
            _remoteFactory = remoteClientFactory;
            _cluster = clusterView;
        }

        public async Task<IReadOnlyList<NodeContainers>> SnapshotAsync(CancellationToken ct)
        {
            ClusterSnapshot snapshot = _cluster.Current();
            List<Task<NodeContainers>> tasks = new List<Task<NodeContainers>>();
            foreach (NodeView node in snapshot.Nodes)
            {
                tasks.Add(SnapshotNodeAsync(node, ct));
            }

            NodeContainers[] results = await Task.WhenAll(tasks);
            return results.ToList();
        }

        public Task<ContainerInfo?> InspectAsync(string nodeId, string containerId, CancellationToken ct)
        {
            return ClientForId(nodeId).InspectAsync(containerId, ct);
        }

        public Task ActionAsync(string nodeId, FleetAction action, string containerId, CancellationToken ct)
        {
            INodeClient client = ClientForId(nodeId);
            return action switch
            {
                FleetAction.Start => client.StartAsync(containerId, ct),
                FleetAction.Stop => client.StopAsync(containerId, ct),
                FleetAction.Restart => client.RestartAsync(containerId, ct),
                _ => throw new ArgumentOutOfRangeException(nameof(action))
            };
        }

        public async Task<IReadOnlyList<NodeUpdates>> CheckUpdatesAsync(CancellationToken ct)
        {
            ClusterSnapshot snapshot = _cluster.Current();
            List<Task<NodeUpdates>> tasks = new List<Task<NodeUpdates>>();
            foreach (NodeView node in snapshot.Nodes)
            {
                tasks.Add(CheckNodeUpdatesAsync(node, ct));
            }

            NodeUpdates[] results = await Task.WhenAll(tasks);
            return results.ToList();
        }

        public Task UpgradeStackAsync(string nodeId, string stackName, CancellationToken ct)
        {
            return ClientForId(nodeId).UpgradeStackAsync(stackName, ct);
        }

        private async Task<NodeUpdates> CheckNodeUpdatesAsync(NodeView node, CancellationToken ct)
        {
            if (!node.IsAlive)
            {
                return new NodeUpdates { NodeId = node.NodeId, IsAlive = false, Updates = new List<ImageUpdate>() };
            }

            try
            {
                INodeClient client = node.NodeId == _selfNodeId ? _local : _remoteFactory(ToPeer(node));
                IReadOnlyList<ImageUpdate> updates = await client.CheckUpdatesAsync(ct);
                return new NodeUpdates { NodeId = node.NodeId, IsAlive = true, Updates = updates };
            }
            catch
            {
                return new NodeUpdates { NodeId = node.NodeId, IsAlive = false, Updates = new List<ImageUpdate>() };
            }
        }

        private async Task<NodeContainers> SnapshotNodeAsync(NodeView node, CancellationToken ct)
        {
            if (!node.IsAlive)
            {
                return Empty(node.NodeId);
            }

            try
            {
                INodeClient client = node.NodeId == _selfNodeId ? _local : _remoteFactory(ToPeer(node));
                GroupedContainers containers = await client.ListGroupedAsync(ct);
                return new NodeContainers { NodeId = node.NodeId, IsAlive = true, Containers = containers };
            }
            catch
            {
                return Empty(node.NodeId);
            }
        }

        private INodeClient ClientForId(string nodeId)
        {
            if (nodeId == _selfNodeId)
            {
                return _local;
            }

            NodeView? node = _cluster.Current().Nodes.FirstOrDefault(n => n.NodeId == nodeId);
            if (node is null)
            {
                throw new InvalidOperationException("Unknown node '" + nodeId + "'.");
            }

            return _remoteFactory(ToPeer(node));
        }

        private static PeerEntry ToPeer(NodeView node)
        {
            return new PeerEntry
            {
                NodeId = node.NodeId,
                Host = node.Host,
                Port = node.Port,
                Priority = node.Priority
            };
        }

        private static NodeContainers Empty(string nodeId)
        {
            return new NodeContainers
            {
                NodeId = nodeId,
                IsAlive = false,
                Containers = new GroupedContainers
                {
                    Stacks = new List<StackInfo>(),
                    Standalone = new List<ContainerInfo>()
                }
            };
        }
    }
}
