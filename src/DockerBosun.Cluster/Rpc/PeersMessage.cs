using System.Collections.Generic;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>A peer list propagated across the cluster.</summary>
    public sealed class PeersMessage
    {
        public List<PeerEntryDto> Peers { get; set; } = new List<PeerEntryDto>();
    }
}
