using System.Collections.Generic;

namespace DockerBosun.Core.Models
{
    /// <summary>A single container on one node, with parsed compose metadata.</summary>
    public sealed record ContainerInfo
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public required string Image { get; init; }
        public string? ImageDigest { get; init; }
        public required ContainerState State { get; init; }
        public required string StatusText { get; init; }

        /// <summary>Compose project name, or null for a standalone container.</summary>
        public string? StackName { get; init; }

        /// <summary>Compose service name within the stack, or null.</summary>
        public string? ServiceName { get; init; }

        /// <summary>Compose working directory (where compose.yaml lives), or null.</summary>
        public string? WorkingDir { get; init; }

        public required IReadOnlyDictionary<string, string> Labels { get; init; }
    }
}
