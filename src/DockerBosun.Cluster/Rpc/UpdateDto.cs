namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Serializable mirror of <see cref="DockerBosun.Core.Models.ImageUpdate"/>.</summary>
    public sealed class UpdateDto
    {
        public string ContainerId { get; set; } = string.Empty;
        public string ContainerName { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string? StackName { get; set; }
        public string? WorkingDir { get; set; }
    }
}
