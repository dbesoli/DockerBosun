using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Configuration;

namespace DockerBosun.Cluster
{
    /// <summary>Pure operations on the peer list: add-or-replace and remove by node id.</summary>
    public static class PeerListOps
    {
        public static List<PeerEntry> Add(IReadOnlyList<PeerEntry> current, PeerEntry peer)
        {
            List<PeerEntry> result = current.Where(p => p.NodeId != peer.NodeId).ToList();
            result.Add(peer);
            return result;
        }

        public static List<PeerEntry> Remove(IReadOnlyList<PeerEntry> current, string nodeId)
        {
            return current.Where(p => p.NodeId != nodeId).ToList();
        }
    }
}
