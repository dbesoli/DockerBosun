using DockerBosun.Core.Models;

namespace DockerBosun.Telegram.Models
{
    /// <summary>A container paired with the node it lives on, for fleet action keyboards.</summary>
    public sealed record NodeButtonItem
    {
        public required string NodeId { get; init; }
        public required ContainerInfo Container { get; init; }
    }
}
