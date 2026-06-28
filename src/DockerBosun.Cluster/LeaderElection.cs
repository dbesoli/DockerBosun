using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Deterministic leader selection: highest-priority alive node, tie-break by id. Pure.</summary>
    public static class LeaderElection
    {
        public static string SelectLeaderId(IEnumerable<NodeView> nodes)
        {
            NodeView? leader = nodes
                .Where(n => n.IsAlive)
                .OrderByDescending(n => n.Priority)
                .ThenBy(n => n.NodeId, System.StringComparer.Ordinal)
                .FirstOrDefault();

            return leader?.NodeId ?? string.Empty;
        }
    }
}
