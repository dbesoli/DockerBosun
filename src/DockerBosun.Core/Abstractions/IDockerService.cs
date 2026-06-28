using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Models;

namespace DockerBosun.Core.Abstractions
{
    /// <summary>Operations against the local Docker engine.</summary>
    public interface IDockerService
    {
        Task<IReadOnlyList<ContainerInfo>> ListContainersAsync(CancellationToken ct);

        Task<GroupedContainers> ListGroupedAsync(CancellationToken ct);

        Task<ContainerInfo?> InspectAsync(string containerId, CancellationToken ct);

        Task StartAsync(string containerId, CancellationToken ct);

        Task StopAsync(string containerId, CancellationToken ct);

        Task RestartAsync(string containerId, CancellationToken ct);
    }
}
