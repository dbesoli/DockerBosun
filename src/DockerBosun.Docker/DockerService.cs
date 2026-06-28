using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Docker.DotNet;
using Docker.DotNet.Models;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Models;

namespace DockerBosun.Docker
{
    /// <summary>Implements <see cref="IDockerService"/> over Docker.DotNet.</summary>
    public sealed class DockerService : IDockerService, System.IDisposable
    {
        private const string ProjectLabel = "com.docker.compose.project";
        private const string ServiceLabel = "com.docker.compose.service";
        private const string WorkingDirLabel = "com.docker.compose.project.working_dir";

        private readonly DockerClient _client;

        public DockerService(DockerClient client)
        {
            _client = client;
        }

        public async Task<IReadOnlyList<ContainerInfo>> ListContainersAsync(CancellationToken ct)
        {
            IList<ContainerListResponse> responses = await _client.Containers.ListContainersAsync(
                new ContainersListParameters { All = true }, ct);

            return responses.Select(Map).ToList();
        }

        public async Task<GroupedContainers> ListGroupedAsync(CancellationToken ct)
        {
            IReadOnlyList<ContainerInfo> containers = await ListContainersAsync(ct);
            return StackGrouper.Group(containers);
        }

        public async Task<ContainerInfo?> InspectAsync(string containerId, CancellationToken ct)
        {
            IList<ContainerListResponse> responses = await _client.Containers.ListContainersAsync(
                new ContainersListParameters { All = true }, ct);

            ContainerListResponse? match = responses.FirstOrDefault(
                c => c.ID == containerId || c.ID.StartsWith(containerId, StringComparison.Ordinal));

            return match is null ? null : Map(match);
        }

        public async Task StartAsync(string containerId, CancellationToken ct)
        {
            // StartContainerAsync returns Task<bool> in Docker.DotNet 3.125.15; result is discarded.
            await _client.Containers.StartContainerAsync(containerId, new ContainerStartParameters(), ct);
        }

        public async Task StopAsync(string containerId, CancellationToken ct)
        {
            // StopContainerAsync returns Task<bool> in Docker.DotNet 3.125.15; result is discarded.
            await _client.Containers.StopContainerAsync(containerId, new ContainerStopParameters(), ct);
        }

        public Task RestartAsync(string containerId, CancellationToken ct)
        {
            return _client.Containers.RestartContainerAsync(containerId, new ContainerRestartParameters(), ct);
        }

        public void Dispose()
        {
            _client.Dispose();
        }

        private static ContainerInfo Map(ContainerListResponse c)
        {
            IDictionary<string, string> labels = c.Labels ?? new Dictionary<string, string>();
            string? stack = labels.TryGetValue(ProjectLabel, out string? p) ? p : null;
            string? service = labels.TryGetValue(ServiceLabel, out string? s) ? s : null;
            string? workingDir = labels.TryGetValue(WorkingDirLabel, out string? w) ? w : null;

            return new ContainerInfo
            {
                Id = c.ID,
                Name = (c.Names?.FirstOrDefault() ?? string.Empty).TrimStart('/'),
                Image = c.Image ?? string.Empty,
                // RepoDigests is not on the list response; populated via image inspect in the Updates milestone.
                ImageDigest = null,
                State = ContainerStateMapper.FromDockerState(c.State),
                StatusText = c.Status ?? string.Empty,
                StackName = stack,
                ServiceName = service,
                WorkingDir = workingDir,
                Labels = new Dictionary<string, string>(labels)
            };
        }
    }
}
