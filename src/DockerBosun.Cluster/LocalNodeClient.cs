using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>An <see cref="INodeClient"/> backed by the local Docker engine.</summary>
    public sealed class LocalNodeClient : INodeClient
    {
        private readonly IDockerService _docker;
        private readonly UpdateChecker _updateChecker;
        private readonly IComposeUpgrader _composeUpgrader;
        private readonly IConfigStore _configStore;

        public LocalNodeClient(
            IDockerService docker,
            UpdateChecker updateChecker,
            IComposeUpgrader composeUpgrader,
            IConfigStore configStore)
        {
            _docker = docker;
            _updateChecker = updateChecker;
            _composeUpgrader = composeUpgrader;
            _configStore = configStore;
        }

        public Task<GroupedContainers> ListGroupedAsync(CancellationToken ct)
        {
            return _docker.ListGroupedAsync(ct);
        }

        public Task<ContainerInfo?> InspectAsync(string containerId, CancellationToken ct)
        {
            return _docker.InspectAsync(containerId, ct);
        }

        public Task StartAsync(string containerId, CancellationToken ct)
        {
            return _docker.StartAsync(containerId, ct);
        }

        public Task StopAsync(string containerId, CancellationToken ct)
        {
            return _docker.StopAsync(containerId, ct);
        }

        public Task RestartAsync(string containerId, CancellationToken ct)
        {
            return _docker.RestartAsync(containerId, ct);
        }

        public async Task<IReadOnlyList<ImageUpdate>> CheckUpdatesAsync(CancellationToken ct)
        {
            IReadOnlyList<ContainerInfo> containers = await _docker.ListContainersAsync(ct);
            IReadOnlyCollection<string> ignored = _configStore.Load().UpdateCheck.Ignored;
            return await _updateChecker.CheckAsync(containers, ignored, ct);
        }

        public async Task UpgradeStackAsync(string stackName, CancellationToken ct)
        {
            IReadOnlyList<ContainerInfo> containers = await _docker.ListContainersAsync(ct);
            string? workingDir = containers
                .Where(container => container.StackName == stackName)
                .Select(container => container.WorkingDir)
                .FirstOrDefault(dir => dir is not null);

            if (workingDir is null)
            {
                throw new System.InvalidOperationException("Stack '" + stackName + "' has no known compose working directory.");
            }

            await _composeUpgrader.UpgradeStackAsync(workingDir, ct);
        }
    }
}
