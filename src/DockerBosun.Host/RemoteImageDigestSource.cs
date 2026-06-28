using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Reads the remote registry index digest via the Docker CLI (reuses docker login).</summary>
    public sealed class RemoteImageDigestSource : IImageDigestSource
    {
        private readonly ILogger<RemoteImageDigestSource> _logger;

        public RemoteImageDigestSource(ILogger<RemoteImageDigestSource> logger)
        {
            _logger = logger;
        }

        public async Task<string?> GetDigestAsync(string image, CancellationToken ct)
        {
            try
            {
                // Limit each registry call to 15 s so a slow/unreachable registry times out to "no update".
                using System.Threading.CancellationTokenSource linked =
                    System.Threading.CancellationTokenSource.CreateLinkedTokenSource(ct);
                linked.CancelAfter(System.TimeSpan.FromSeconds(15));

                ProcessRunner.ProcessResult result = await ProcessRunner.RunAsync(
                    "docker",
                    new string[] { "buildx", "imagetools", "inspect", image, "--format", "{{.Manifest.Digest}}" },
                    null,
                    linked.Token);

                if (result.ExitCode != 0)
                {
                    _logger.LogDebug("Remote digest lookup for {Image} failed: {Err}", image, result.StdErr.Trim());
                    return null;
                }

                return DigestParsing.NormalizeDigest(result.StdOut);
            }
            catch (System.Exception ex)
            {
                _logger.LogDebug(ex, "Remote digest lookup for {Image} threw.", image);
                return null;
            }
        }
    }
}
