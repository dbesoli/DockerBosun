namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Heartbeat exchanged between peers.</summary>
    public sealed class HeartbeatMessage
    {
        public string NodeId { get; set; } = string.Empty;
        public int Priority { get; set; }
        public string LeaderId { get; set; } = string.Empty;
    }
}
