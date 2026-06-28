namespace DockerBosun.Cluster.Rpc
{
    /// <summary>A request to upgrade a compose stack by name on a node.</summary>
    public sealed class UpgradeMessage
    {
        public string StackName { get; set; } = string.Empty;
    }
}
