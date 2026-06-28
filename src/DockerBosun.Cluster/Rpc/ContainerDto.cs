using System.Collections.Generic;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Serializable mirror of <see cref="DockerBosun.Core.Models.ContainerInfo"/>.</summary>
    public sealed class ContainerDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string? ImageDigest { get; set; }
        public string State { get; set; } = string.Empty;
        public string StatusText { get; set; } = string.Empty;
        public string? StackName { get; set; }
        public string? ServiceName { get; set; }
        public string? WorkingDir { get; set; }
        public Dictionary<string, string> Labels { get; set; } = new Dictionary<string, string>();
    }
}
