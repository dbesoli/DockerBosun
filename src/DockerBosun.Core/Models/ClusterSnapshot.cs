using System.Collections.Generic;

namespace DockerBosun.Core.Models
{
    /// <summary>A point-in-time view of the whole cluster.</summary>
    public sealed record ClusterSnapshot
    {
        public required string LeaderId { get; init; }
        public required IReadOnlyList<NodeView> Nodes { get; init; }
    }
}
