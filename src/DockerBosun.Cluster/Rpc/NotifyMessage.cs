namespace DockerBosun.Cluster.Rpc
{
    /// <summary>A container event pushed from a follower to the leader for Telegram delivery.</summary>
    public sealed class NotifyMessage
    {
        public string NodeId { get; set; } = string.Empty;
        public string ContainerName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string? Image { get; set; }
    }
}
