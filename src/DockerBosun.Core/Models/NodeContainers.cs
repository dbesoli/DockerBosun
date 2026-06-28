namespace DockerBosun.Core.Models
{
    /// <summary>One node's containers within a fleet snapshot.</summary>
    public sealed record NodeContainers
    {
        public required string NodeId { get; init; }
        public required bool IsAlive { get; init; }
        public required GroupedContainers Containers { get; init; }
    }
}
