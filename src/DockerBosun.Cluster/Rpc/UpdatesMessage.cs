using System.Collections.Generic;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>A node's list of available image updates.</summary>
    public sealed class UpdatesMessage
    {
        public List<UpdateDto> Updates { get; set; } = new List<UpdateDto>();
    }
}
