namespace DockerBosun.Cluster.Rpc
{
    /// <summary>A container lifecycle action request sent to a node.</summary>
    public sealed class ActionMessage
    {
        public string Action { get; set; } = string.Empty;
        public string ContainerId { get; set; } = string.Empty;
    }
}
