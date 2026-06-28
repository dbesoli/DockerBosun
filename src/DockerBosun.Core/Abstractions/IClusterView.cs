using DockerBosun.Core.Models;

namespace DockerBosun.Core.Abstractions
{
    /// <summary>Read-only access to the latest cluster snapshot.</summary>
    public interface IClusterView
    {
        ClusterSnapshot Current();
    }
}
