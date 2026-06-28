using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster.Tests.Fakes
{
    public sealed record NodeActionCall(string Kind, string ContainerId);

    public sealed class FakeNodeClient : INodeClient
    {
        public GroupedContainers Grouped { get; set; } =
            new GroupedContainers { Stacks = new List<StackInfo>(), Standalone = new List<ContainerInfo>() };
        public System.Exception? ListException { get; set; }
        public List<NodeActionCall> Calls { get; } = new List<NodeActionCall>();

        public Task<GroupedContainers> ListGroupedAsync(CancellationToken ct)
        {
            if (ListException is not null)
            {
                throw ListException;
            }

            return Task.FromResult(Grouped);
        }

        public Task<ContainerInfo?> InspectAsync(string containerId, CancellationToken ct)
        {
            Calls.Add(new NodeActionCall("inspect", containerId));
            return Task.FromResult<ContainerInfo?>(null);
        }

        public Task StartAsync(string containerId, CancellationToken ct)
        {
            Calls.Add(new NodeActionCall("start", containerId));
            return Task.CompletedTask;
        }

        public Task StopAsync(string containerId, CancellationToken ct)
        {
            Calls.Add(new NodeActionCall("stop", containerId));
            return Task.CompletedTask;
        }

        public Task RestartAsync(string containerId, CancellationToken ct)
        {
            Calls.Add(new NodeActionCall("restart", containerId));
            return Task.CompletedTask;
        }

        public List<ImageUpdate> Updates { get; set; } = new List<ImageUpdate>();

        public List<string> Upgraded { get; } = new List<string>();

        public System.Exception? UpdatesException { get; set; }

        public Task<IReadOnlyList<ImageUpdate>> CheckUpdatesAsync(CancellationToken ct)
        {
            if (UpdatesException is not null)
            {
                throw UpdatesException;
            }

            return Task.FromResult<IReadOnlyList<ImageUpdate>>(Updates);
        }

        public Task UpgradeStackAsync(string stackName, CancellationToken ct)
        {
            Upgraded.Add(stackName);
            return Task.CompletedTask;
        }
    }
}
