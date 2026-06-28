using System.Collections.Generic;
using DockerBosun.Cluster;
using DockerBosun.Core.Models;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class LeaderElectionTests
    {
        private static NodeView Node(string id, int priority, bool alive)
        {
            return new NodeView
            {
                NodeId = id,
                Host = "h",
                Port = 9100,
                Priority = priority,
                IsAlive = alive,
                Role = NodeRole.Follower
            };
        }

        [Fact]
        public void SelectLeaderId_HighestPriorityAliveWins()
        {
            List<NodeView> nodes = new List<NodeView>
            {
                Node("macmini", 50, true),
                Node("rpi5", 100, true)
            };

            Assert.Equal("rpi5", LeaderElection.SelectLeaderId(nodes));
        }

        [Fact]
        public void SelectLeaderId_SkipsDeadHighestPriority()
        {
            List<NodeView> nodes = new List<NodeView>
            {
                Node("rpi5", 100, false),
                Node("macmini", 50, true)
            };

            Assert.Equal("macmini", LeaderElection.SelectLeaderId(nodes));
        }

        [Fact]
        public void SelectLeaderId_TieBrokenByNodeIdOrdinalAscending()
        {
            List<NodeView> nodes = new List<NodeView>
            {
                Node("bbb", 100, true),
                Node("aaa", 100, true)
            };

            Assert.Equal("aaa", LeaderElection.SelectLeaderId(nodes));
        }

        [Fact]
        public void SelectLeaderId_NoAliveNodes_ReturnsEmpty()
        {
            List<NodeView> nodes = new List<NodeView>
            {
                Node("rpi5", 100, false)
            };

            Assert.Equal(string.Empty, LeaderElection.SelectLeaderId(nodes));
        }
    }
}
