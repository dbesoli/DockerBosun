using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Tests.Fakes;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class FleetServiceTests
    {
        private static NodeView View(string id, bool alive)
        {
            return new NodeView
            {
                NodeId = id,
                Host = "10.0.0.1",
                Port = 9100,
                Priority = 50,
                IsAlive = alive,
                Role = NodeRole.Follower
            };
        }

        private static GroupedContainers OneContainer(string name)
        {
            return new GroupedContainers
            {
                Stacks = new List<StackInfo>(),
                Standalone = new List<ContainerInfo>
                {
                    new ContainerInfo { Id = name + "-id", Name = name, Image = "i", State = ContainerState.Running, StatusText = "s", Labels = new Dictionary<string, string>() }
                }
            };
        }

        private static ImageUpdate Update(string name)
        {
            return new ImageUpdate
            {
                ContainerId = name + "-id",
                ContainerName = name,
                Image = "img:latest",
                StackName = "s",
                WorkingDir = "/x/s"
            };
        }

        [Fact]
        public async Task SnapshotAsync_AggregatesSelfAndAlivePeer()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient { Grouped = OneContainer("web") };
            FakeNodeClient remote = new FakeNodeClient { Grouped = OneContainer("db") };
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            IReadOnlyList<NodeContainers> result = await fleet.SnapshotAsync(CancellationToken.None);

            NodeContainers self = result.Single(n => n.NodeId == "rpi5");
            NodeContainers peer = result.Single(n => n.NodeId == "macmini");
            Assert.True(self.IsAlive);
            Assert.Equal("web", self.Containers.Standalone[0].Name);
            Assert.True(peer.IsAlive);
            Assert.Equal("db", peer.Containers.Standalone[0].Name);
        }

        [Fact]
        public async Task SnapshotAsync_DeadNode_EmptyAndNotAlive()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", false) }
            };
            FakeNodeClient local = new FakeNodeClient { Grouped = OneContainer("web") };
            FleetService fleet = new FleetService("rpi5", local, _ => new FakeNodeClient(), cluster);

            IReadOnlyList<NodeContainers> result = await fleet.SnapshotAsync(CancellationToken.None);

            NodeContainers peer = result.Single(n => n.NodeId == "macmini");
            Assert.False(peer.IsAlive);
            Assert.Empty(peer.Containers.Standalone);
        }

        [Fact]
        public async Task SnapshotAsync_NodeThrows_IsolatedToNotAlive()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient { Grouped = OneContainer("web") };
            FakeNodeClient remote = new FakeNodeClient { ListException = new System.InvalidOperationException("boom") };
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            IReadOnlyList<NodeContainers> result = await fleet.SnapshotAsync(CancellationToken.None);

            NodeContainers peer = result.Single(n => n.NodeId == "macmini");
            Assert.False(peer.IsAlive);
            Assert.True(result.Single(n => n.NodeId == "rpi5").IsAlive);
        }

        [Fact]
        public async Task ActionAsync_Self_RoutesToLocal()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot { LeaderId = "rpi5", Nodes = new List<NodeView> { View("rpi5", true) } };
            FakeNodeClient local = new FakeNodeClient();
            FakeNodeClient remote = new FakeNodeClient();
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            await fleet.ActionAsync("rpi5", FleetAction.Stop, "abc", CancellationToken.None);

            Assert.Equal(new NodeActionCall("stop", "abc"), Assert.Single(local.Calls));
            Assert.Empty(remote.Calls);
        }

        [Fact]
        public async Task ActionAsync_Remote_RoutesToRemote()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient();
            FakeNodeClient remote = new FakeNodeClient();
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            await fleet.ActionAsync("macmini", FleetAction.Restart, "xyz", CancellationToken.None);

            Assert.Equal(new NodeActionCall("restart", "xyz"), Assert.Single(remote.Calls));
            Assert.Empty(local.Calls);
        }

        [Fact]
        public async Task InspectAsync_Remote_RoutesToRemote()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient();
            FakeNodeClient remote = new FakeNodeClient();
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            await fleet.InspectAsync("macmini", "cid", CancellationToken.None);

            Assert.Equal(new NodeActionCall("inspect", "cid"), Assert.Single(remote.Calls));
        }

        [Fact]
        public async Task CheckUpdatesAsync_AggregatesSelfAndAlivePeer()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient { Updates = new List<ImageUpdate> { Update("web") } };
            FakeNodeClient remote = new FakeNodeClient { Updates = new List<ImageUpdate> { Update("db") } };
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            IReadOnlyList<NodeUpdates> result = await fleet.CheckUpdatesAsync(CancellationToken.None);

            NodeUpdates self = result.Single(n => n.NodeId == "rpi5");
            NodeUpdates peer = result.Single(n => n.NodeId == "macmini");
            Assert.True(self.IsAlive);
            Assert.Equal("web", self.Updates[0].ContainerName);
            Assert.Equal("db", peer.Updates[0].ContainerName);
        }

        [Fact]
        public async Task CheckUpdatesAsync_DeadNode_EmptyNotAlive()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", false) }
            };
            FakeNodeClient local = new FakeNodeClient { Updates = new List<ImageUpdate> { Update("web") } };
            FleetService fleet = new FleetService("rpi5", local, _ => new FakeNodeClient(), cluster);

            IReadOnlyList<NodeUpdates> result = await fleet.CheckUpdatesAsync(CancellationToken.None);

            NodeUpdates peer = result.Single(n => n.NodeId == "macmini");
            Assert.False(peer.IsAlive);
            Assert.Empty(peer.Updates);
        }

        [Fact]
        public async Task CheckUpdatesAsync_NodeThrows_Isolated()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient { Updates = new List<ImageUpdate> { Update("web") } };
            FakeNodeClient remote = new FakeNodeClient { UpdatesException = new System.InvalidOperationException("boom") };
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            IReadOnlyList<NodeUpdates> result = await fleet.CheckUpdatesAsync(CancellationToken.None);

            Assert.False(result.Single(n => n.NodeId == "macmini").IsAlive);
            Assert.True(result.Single(n => n.NodeId == "rpi5").IsAlive);
        }

        [Fact]
        public async Task UpgradeStackAsync_Self_RoutesToLocal()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot { LeaderId = "rpi5", Nodes = new List<NodeView> { View("rpi5", true) } };
            FakeNodeClient local = new FakeNodeClient();
            FakeNodeClient remote = new FakeNodeClient();
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            await fleet.UpgradeStackAsync("rpi5", "blog", CancellationToken.None);

            Assert.Equal("blog", Assert.Single(local.Upgraded));
            Assert.Empty(remote.Upgraded);
        }

        [Fact]
        public async Task UpgradeStackAsync_Remote_RoutesToRemote()
        {
            FakeClusterView cluster = new FakeClusterView();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView> { View("rpi5", true), View("macmini", true) }
            };
            FakeNodeClient local = new FakeNodeClient();
            FakeNodeClient remote = new FakeNodeClient();
            FleetService fleet = new FleetService("rpi5", local, _ => remote, cluster);

            await fleet.UpgradeStackAsync("macmini", "blog", CancellationToken.None);

            Assert.Equal("blog", Assert.Single(remote.Upgraded));
            Assert.Empty(local.Upgraded);
        }
    }
}
