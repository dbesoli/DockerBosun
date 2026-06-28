namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Serializable mirror of <see cref="DockerBosun.Core.Configuration.PeerEntry"/>.</summary>
    public sealed class PeerEntryDto
    {
        public string NodeId { get; set; } = string.Empty;
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; }
        public int Priority { get; set; }
    }
}
