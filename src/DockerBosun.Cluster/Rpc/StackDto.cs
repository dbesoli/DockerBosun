using System.Collections.Generic;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Serializable mirror of <see cref="DockerBosun.Core.Models.StackInfo"/>.</summary>
    public sealed class StackDto
    {
        public string Name { get; set; } = string.Empty;
        public string? WorkingDir { get; set; }
        public List<ContainerDto> Containers { get; set; } = new List<ContainerDto>();
    }
}
