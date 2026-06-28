using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Typed RPC calls to a peer node.</summary>
    public interface IRpcClient
    {
        Task<HeartbeatMessage> SendHeartbeatAsync(PeerEntry peer, HeartbeatMessage self, CancellationToken ct);

        Task<GroupedContainers> GetContainersAsync(PeerEntry peer, CancellationToken ct);

        Task SendActionAsync(PeerEntry peer, ActionMessage action, CancellationToken ct);

        Task<ContainerInfo?> InspectAsync(PeerEntry peer, string containerId, CancellationToken ct);

        Task SendPeersAsync(PeerEntry peer, PeersMessage peers, CancellationToken ct);

        Task<IReadOnlyList<ImageUpdate>> CheckUpdatesAsync(PeerEntry peer, CancellationToken ct);

        Task UpgradeStackAsync(PeerEntry peer, UpgradeMessage upgrade, CancellationToken ct);

        Task NotifyAsync(PeerEntry peer, NotifyMessage message, CancellationToken ct);
    }
}
