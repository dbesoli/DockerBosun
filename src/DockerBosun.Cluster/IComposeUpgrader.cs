using System.Threading;
using System.Threading.Tasks;

namespace DockerBosun.Cluster
{
    /// <summary>Upgrades a compose stack in place (pull + up -d) in its working directory.</summary>
    public interface IComposeUpgrader
    {
        Task UpgradeStackAsync(string workingDir, CancellationToken ct);
    }
}
