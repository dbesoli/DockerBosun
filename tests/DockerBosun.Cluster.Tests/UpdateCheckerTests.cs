using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Tests.Fakes;
using DockerBosun.Core.Models;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class UpdateCheckerTests
    {
        private static ContainerInfo Container(string id, string name, string image, string? stack, string? workingDir)
        {
            return new ContainerInfo
            {
                Id = id,
                Name = name,
                Image = image,
                State = ContainerState.Running,
                StatusText = "Up",
                StackName = stack,
                WorkingDir = workingDir,
                Labels = new Dictionary<string, string>()
            };
        }

        private static readonly string[] NoneIgnored = new string[0];

        [Fact]
        public async Task CheckAsync_SameDigest_NoUpdate()
        {
            FakeDigestSource local = new FakeDigestSource();
            FakeDigestSource remote = new FakeDigestSource();
            local.Digests["nginx:latest"] = "sha256:aaa";
            remote.Digests["nginx:latest"] = "sha256:aaa";
            UpdateChecker checker = new UpdateChecker(local, remote);

            IReadOnlyList<ImageUpdate> result = await checker.CheckAsync(
                new List<ContainerInfo> { Container("c1", "web", "nginx:latest", "blog", "/x/blog") },
                NoneIgnored, CancellationToken.None);

            Assert.Empty(result);
        }

        [Fact]
        public async Task CheckAsync_DifferentDigest_EmitsUpdate()
        {
            FakeDigestSource local = new FakeDigestSource();
            FakeDigestSource remote = new FakeDigestSource();
            local.Digests["nginx:latest"] = "sha256:old";
            remote.Digests["nginx:latest"] = "sha256:new";
            UpdateChecker checker = new UpdateChecker(local, remote);

            IReadOnlyList<ImageUpdate> result = await checker.CheckAsync(
                new List<ContainerInfo> { Container("c1", "web", "nginx:latest", "blog", "/x/blog") },
                NoneIgnored, CancellationToken.None);

            ImageUpdate update = Assert.Single(result);
            Assert.Equal("web", update.ContainerName);
            Assert.Equal("blog", update.StackName);
            Assert.Equal("/x/blog", update.WorkingDir);
        }

        [Fact]
        public async Task CheckAsync_IgnoredName_Skipped()
        {
            FakeDigestSource local = new FakeDigestSource();
            FakeDigestSource remote = new FakeDigestSource();
            local.Digests["nginx:latest"] = "sha256:old";
            remote.Digests["nginx:latest"] = "sha256:new";
            UpdateChecker checker = new UpdateChecker(local, remote);

            IReadOnlyList<ImageUpdate> result = await checker.CheckAsync(
                new List<ContainerInfo> { Container("c1", "watchtower", "nginx:latest", null, null) },
                new string[] { "watchtower" }, CancellationToken.None);

            Assert.Empty(result);
        }

        [Fact]
        public async Task CheckAsync_NullRemoteDigest_NoUpdate()
        {
            FakeDigestSource local = new FakeDigestSource();
            FakeDigestSource remote = new FakeDigestSource();
            local.Digests["mybuild:latest"] = "sha256:local";
            // remote has no entry -> null (locally-built image)
            UpdateChecker checker = new UpdateChecker(local, remote);

            IReadOnlyList<ImageUpdate> result = await checker.CheckAsync(
                new List<ContainerInfo> { Container("c1", "app", "mybuild:latest", null, null) },
                NoneIgnored, CancellationToken.None);

            Assert.Empty(result);
        }

        [Fact]
        public async Task CheckAsync_SharedImage_QueriedOnce_BothEmitted()
        {
            FakeDigestSource local = new FakeDigestSource();
            FakeDigestSource remote = new FakeDigestSource();
            local.Digests["nginx:latest"] = "sha256:old";
            remote.Digests["nginx:latest"] = "sha256:new";
            UpdateChecker checker = new UpdateChecker(local, remote);

            IReadOnlyList<ImageUpdate> result = await checker.CheckAsync(
                new List<ContainerInfo>
                {
                    Container("c1", "web", "nginx:latest", "blog", "/x/blog"),
                    Container("c2", "web2", "nginx:latest", "blog", "/x/blog")
                },
                NoneIgnored, CancellationToken.None);

            Assert.Equal(2, result.Count);
            Assert.Equal(1, remote.CallCount);
            Assert.Equal(1, local.CallCount);
        }
    }
}
