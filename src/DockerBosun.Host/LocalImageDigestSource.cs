using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Docker.DotNet;
using Docker.DotNet.Models;
using DockerBosun.Cluster;
using DockerBosun.Core.Abstractions;

namespace DockerBosun.Host
{
    /// <summary>Reads the local image digest from the Docker engine via RepoDigests.</summary>
    public sealed class LocalImageDigestSource : IImageDigestSource
    {
        private readonly DockerClient _client;

        public LocalImageDigestSource(DockerClient client)
        {
            _client = client;
        }

        public async Task<string?> GetDigestAsync(string image, CancellationToken ct)
        {
            try
            {
                ImageInspectResponse response = await _client.Images.InspectImageAsync(image, ct);
                string? repoDigest = response.RepoDigests?.FirstOrDefault();
                return DigestParsing.ExtractDigest(repoDigest);
            }
            catch (DockerImageNotFoundException)
            {
                return null;
            }
        }
    }
}
