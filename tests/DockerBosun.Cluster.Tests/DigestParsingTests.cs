using DockerBosun.Cluster;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class DigestParsingTests
    {
        [Fact]
        public void ExtractDigest_RepoDigest_ReturnsShaPart()
        {
            Assert.Equal("sha256:abc", DigestParsing.ExtractDigest("nginx@sha256:abc"));
        }

        [Fact]
        public void ExtractDigest_NoAt_ReturnsNull()
        {
            Assert.Null(DigestParsing.ExtractDigest("nginx:latest"));
        }

        [Fact]
        public void ExtractDigest_Null_ReturnsNull()
        {
            Assert.Null(DigestParsing.ExtractDigest(null));
        }

        [Fact]
        public void NormalizeDigest_TrimsWhitespace()
        {
            Assert.Equal("sha256:abc", DigestParsing.NormalizeDigest("  sha256:abc \n"));
        }

        [Fact]
        public void NormalizeDigest_NonSha_ReturnsNull()
        {
            Assert.Null(DigestParsing.NormalizeDigest("garbage"));
        }

        [Fact]
        public void NormalizeDigest_Empty_ReturnsNull()
        {
            Assert.Null(DigestParsing.NormalizeDigest(""));
        }
    }
}
