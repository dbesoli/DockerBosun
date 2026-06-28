using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Models;

namespace DockerBosun.Telegram.Tests.Fakes
{
    public sealed record FleetActionCall(string NodeId, FleetAction Action, string ContainerId);

    public sealed class FakeFleetService : IFleetService
    {
        public List<NodeContainers> Nodes { get; set; } = new List<NodeContainers>();
        public List<FleetActionCall> Actions { get; } = new List<FleetActionCall>();
        public System.Exception? ActionException { get; set; }

        public Task<IReadOnlyList<NodeContainers>> SnapshotAsync(CancellationToken ct)
        {
            return Task.FromResult<IReadOnlyList<NodeContainers>>(Nodes);
        }

        public Task<ContainerInfo?> InspectAsync(string nodeId, string containerId, CancellationToken ct)
        {
            if (ActionException is not null)
            {
                throw ActionException;
            }

            ContainerInfo? match = Nodes
                .Where(n => n.NodeId == nodeId)
                .SelectMany(n => n.Containers.Stacks.SelectMany(s => s.Containers).Concat(n.Containers.Standalone))
                .FirstOrDefault(c => c.Id.StartsWith(containerId, System.StringComparison.Ordinal));
            return Task.FromResult(match);
        }

        public Task ActionAsync(string nodeId, FleetAction action, string containerId, CancellationToken ct)
        {
            if (ActionException is not null)
            {
                throw ActionException;
            }

            Actions.Add(new FleetActionCall(nodeId, action, containerId));
            return Task.CompletedTask;
        }

        public List<NodeUpdates> UpdateNodes { get; set; } = new List<NodeUpdates>();
        public List<(string NodeId, string StackName)> Upgrades { get; } = new List<(string, string)>();
        public System.Exception? UpgradeException { get; set; }

        public Task<IReadOnlyList<NodeUpdates>> CheckUpdatesAsync(CancellationToken ct)
        {
            return Task.FromResult<IReadOnlyList<NodeUpdates>>(UpdateNodes);
        }

        public Task UpgradeStackAsync(string nodeId, string stackName, CancellationToken ct)
        {
            if (UpgradeException is not null)
            {
                throw UpgradeException;
            }

            Upgrades.Add((nodeId, stackName));
            return Task.CompletedTask;
        }
    }
}
