using System.Collections.Generic;

namespace DockerBosun.Core.Configuration
{
    /// <summary>The mutable cluster.json document.</summary>
    public sealed class ClusterFile
    {
        public List<PeerEntry> Peers { get; set; } = new List<PeerEntry>();
        public UpdateCheckConfig UpdateCheck { get; set; } = new UpdateCheckConfig();
        public EventsConfig Events { get; set; } = new EventsConfig();
    }
}
