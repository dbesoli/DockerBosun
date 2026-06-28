using System.Collections.Generic;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Serializable mirror of <see cref="DockerBosun.Core.Models.GroupedContainers"/>.</summary>
    public sealed class ContainersMessage
    {
        public List<StackDto> Stacks { get; set; } = new List<StackDto>();
        public List<ContainerDto> Standalone { get; set; } = new List<ContainerDto>();
    }
}
