namespace DockerBosun.Core.Models
{
    /// <summary>A Docker container lifecycle event observed on a node.</summary>
    public sealed record ContainerEvent
    {
        public required string NodeId { get; init; }
        public required string ContainerName { get; init; }
        public required string Action { get; init; }
        public string? Image { get; init; }
    }
}
