namespace DockerBosun.Core.Models
{
    /// <summary>Runtime view of one cluster node.</summary>
    public sealed record NodeView
    {
        public required string NodeId { get; init; }
        public required string Host { get; init; }
        public required int Port { get; init; }
        public required int Priority { get; init; }
        public required bool IsAlive { get; init; }
        public required NodeRole Role { get; init; }
        public int ContainerCount { get; init; }
    }
}
