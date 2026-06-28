using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Upgrades a compose stack in place via the docker CLI (pull then up -d).</summary>
    public sealed class ComposeUpgrader : IComposeUpgrader
    {
        private readonly ILogger<ComposeUpgrader> _logger;

        public ComposeUpgrader(ILogger<ComposeUpgrader> logger)
        {
            _logger = logger;
        }

        public async Task UpgradeStackAsync(string workingDir, CancellationToken ct)
        {
            await RunAsync(workingDir, new string[] { "compose", "pull" }, ct);
            await RunAsync(workingDir, new string[] { "compose", "up", "-d" }, ct);
            _logger.LogInformation("Upgraded compose stack in {WorkingDir}.", workingDir);
        }

        private static async Task RunAsync(string workingDir, string[] arguments, CancellationToken ct)
        {
            ProcessRunner.ProcessResult result = await ProcessRunner.RunAsync("docker", arguments, workingDir, ct);
            if (result.ExitCode != 0)
            {
                string detail = string.IsNullOrWhiteSpace(result.StdErr) ? result.StdOut : result.StdErr;
                throw new System.InvalidOperationException("docker " + string.Join(" ", arguments) + " failed: " + detail.Trim());
            }
        }
    }
}
