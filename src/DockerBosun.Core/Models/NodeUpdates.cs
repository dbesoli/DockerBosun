using System.Collections.Generic;

namespace DockerBosun.Core.Models
{
    /// <summary>The available updates on one node within a fleet update check.</summary>
    public sealed record NodeUpdates
    {
        public required string NodeId { get; init; }
        public required bool IsAlive { get; init; }
        public required IReadOnlyList<ImageUpdate> Updates { get; init; }
    }
}
