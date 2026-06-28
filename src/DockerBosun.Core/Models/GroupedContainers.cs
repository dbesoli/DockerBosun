using System.Collections.Generic;

namespace DockerBosun.Core.Models
{
    /// <summary>Containers split into compose stacks and standalone containers.</summary>
    public sealed record GroupedContainers
    {
        public required IReadOnlyList<StackInfo> Stacks { get; init; }
        public required IReadOnlyList<ContainerInfo> Standalone { get; init; }
    }
}
