using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Models;

namespace DockerBosun.Core.Abstractions
{
    /// <summary>Operations across the whole fleet of nodes (local + remote).</summary>
    public interface IFleetService
    {
        Task<IReadOnlyList<NodeContainers>> SnapshotAsync(CancellationToken ct);

        Task<ContainerInfo?> InspectAsync(string nodeId, string containerId, CancellationToken ct);

        Task ActionAsync(string nodeId, FleetAction action, string containerId, CancellationToken ct);

        Task<IReadOnlyList<NodeUpdates>> CheckUpdatesAsync(CancellationToken ct);

        Task UpgradeStackAsync(string nodeId, string stackName, CancellationToken ct);
    }
}
