using System.Collections.Generic;

namespace DockerBosun.Core.Models
{
    /// <summary>A compose project (stack) and the containers that belong to it.</summary>
    public sealed record StackInfo
    {
        public required string Name { get; init; }
        public string? WorkingDir { get; init; }
        public required IReadOnlyList<ContainerInfo> Containers { get; init; }
    }
}
