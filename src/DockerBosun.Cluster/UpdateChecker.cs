using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Detects which containers have a newer image than the local one. Pure aside from the
    /// injected digest sources; queries each distinct image's digests once per call.</summary>
    public sealed class UpdateChecker
    {
        private readonly IImageDigestSource _local;
        private readonly IImageDigestSource _remote;

        public UpdateChecker(IImageDigestSource local, IImageDigestSource remote)
        {
            _local = local;
            _remote = remote;
        }

        public async Task<IReadOnlyList<ImageUpdate>> CheckAsync(
            IEnumerable<ContainerInfo> containers,
            IReadOnlyCollection<string> ignored,
            CancellationToken ct)
        {
            List<ContainerInfo> candidates = containers
                .Where(container => !ignored.Contains(container.Name))
                .ToList();

            Dictionary<string, bool> hasUpdateByImage = new Dictionary<string, bool>();
            foreach (string image in candidates.Select(container => container.Image).Distinct())
            {
                string? localDigest = await _local.GetDigestAsync(image, ct);
                string? remoteDigest = await _remote.GetDigestAsync(image, ct);
                bool hasUpdate = localDigest is not null && remoteDigest is not null && localDigest != remoteDigest;
                hasUpdateByImage[image] = hasUpdate;
            }

            List<ImageUpdate> updates = new List<ImageUpdate>();
            foreach (ContainerInfo container in candidates)
            {
                if (hasUpdateByImage.TryGetValue(container.Image, out bool hasUpdate) && hasUpdate)
                {
                    updates.Add(new ImageUpdate
                    {
                        ContainerId = container.Id,
                        ContainerName = container.Name,
                        Image = container.Image,
                        StackName = container.StackName,
                        WorkingDir = container.WorkingDir
                    });
                }
            }

            return updates;
        }
    }
}
