namespace DockerBosun.Core.Configuration
{
    /// <summary>One peer node as stored in cluster.json.</summary>
    public sealed class PeerEntry
    {
        public string NodeId { get; set; } = string.Empty;
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; }
        public int Priority { get; set; }
    }
}
