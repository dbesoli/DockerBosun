using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Docker operations against a single node (local or remote).</summary>
    public interface INodeClient
    {
        Task<GroupedContainers> ListGroupedAsync(CancellationToken ct);

        Task<ContainerInfo?> InspectAsync(string containerId, CancellationToken ct);

        Task StartAsync(string containerId, CancellationToken ct);

        Task StopAsync(string containerId, CancellationToken ct);

        Task RestartAsync(string containerId, CancellationToken ct);

        Task<IReadOnlyList<ImageUpdate>> CheckUpdatesAsync(CancellationToken ct);

        Task UpgradeStackAsync(string stackName, CancellationToken ct);
    }
}
