using System.Collections.Generic;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Models;

namespace DockerBosun.Telegram.Tests.Fakes
{
    public sealed class FakeClusterView : IClusterView
    {
        public ClusterSnapshot Snapshot { get; set; } =
            new ClusterSnapshot { LeaderId = string.Empty, Nodes = new List<NodeView>() };

        public ClusterSnapshot Current()
        {
            return Snapshot;
        }
    }
}
