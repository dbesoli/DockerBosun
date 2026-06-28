using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>An <see cref="INodeClient"/> backed by RPC calls to a remote peer.</summary>
    public sealed class RemoteNodeClient : INodeClient
    {
        private readonly IRpcClient _rpc;
        private readonly PeerEntry _peer;

        public RemoteNodeClient(IRpcClient rpc, PeerEntry peer)
        {
            _rpc = rpc;
            _peer = peer;
        }

        public Task<GroupedContainers> ListGroupedAsync(CancellationToken ct)
        {
            return _rpc.GetContainersAsync(_peer, ct);
        }

        public Task<ContainerInfo?> InspectAsync(string containerId, CancellationToken ct)
        {
            return _rpc.InspectAsync(_peer, containerId, ct);
        }

        public Task StartAsync(string containerId, CancellationToken ct)
        {
            return _rpc.SendActionAsync(_peer, new ActionMessage { Action = "start", ContainerId = containerId }, ct);
        }

        public Task StopAsync(string containerId, CancellationToken ct)
        {
            return _rpc.SendActionAsync(_peer, new ActionMessage { Action = "stop", ContainerId = containerId }, ct);
        }

        public Task RestartAsync(string containerId, CancellationToken ct)
        {
            return _rpc.SendActionAsync(_peer, new ActionMessage { Action = "restart", ContainerId = containerId }, ct);
        }

        public Task<IReadOnlyList<ImageUpdate>> CheckUpdatesAsync(CancellationToken ct)
        {
            return _rpc.CheckUpdatesAsync(_peer, ct);
        }

        public Task UpgradeStackAsync(string stackName, CancellationToken ct)
        {
            return _rpc.UpgradeStackAsync(_peer, new UpgradeMessage { StackName = stackName }, ct);
        }
    }
}
