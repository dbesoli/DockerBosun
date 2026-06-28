using System;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Streams local Docker container events, invoking the handler per event until cancelled.</summary>
    public interface IDockerEventSource
    {
        Task WatchAsync(Func<ContainerEvent, Task> onEvent, CancellationToken ct);
    }
}
