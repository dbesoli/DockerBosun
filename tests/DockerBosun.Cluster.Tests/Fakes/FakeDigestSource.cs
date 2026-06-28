using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;

namespace DockerBosun.Cluster.Tests.Fakes
{
    public sealed class FakeDigestSource : IImageDigestSource
    {
        public Dictionary<string, string?> Digests { get; } = new Dictionary<string, string?>();
        public int CallCount { get; private set; }

        public Task<string?> GetDigestAsync(string image, CancellationToken ct)
        {
            CallCount = CallCount + 1;
            return Task.FromResult(Digests.TryGetValue(image, out string? digest) ? digest : null);
        }
    }
}
