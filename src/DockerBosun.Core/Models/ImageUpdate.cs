namespace DockerBosun.Core.Models
{
    /// <summary>A container whose image has a newer version available in the registry.</summary>
    public sealed record ImageUpdate
    {
        public required string ContainerId { get; init; }
        public required string ContainerName { get; init; }
        public required string Image { get; init; }
        public string? StackName { get; init; }
        public string? WorkingDir { get; init; }
    }
}
