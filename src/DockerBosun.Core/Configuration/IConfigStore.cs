namespace DockerBosun.Core.Configuration
{
    /// <summary>Loads and persists the mutable cluster.json document.</summary>
    public interface IConfigStore
    {
        ClusterFile Load();

        void Save(ClusterFile file);
    }
}
