using System.Collections.Generic;
using System.Linq;
using DockerBosun.Cluster;
using DockerBosun.Core.Configuration;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class PeerListOpsTests
    {
        private static PeerEntry Peer(string id, int priority)
        {
            return new PeerEntry { NodeId = id, Host = "h", Port = 9100, Priority = priority };
        }

        [Fact]
        public void Add_NewPeer_Appends()
        {
            List<PeerEntry> current = new List<PeerEntry> { Peer("rpi5", 100) };

            List<PeerEntry> result = PeerListOps.Add(current, Peer("macmini", 50));

            Assert.Equal(2, result.Count);
            Assert.Contains(result, p => p.NodeId == "macmini");
        }

        [Fact]
        public void Add_ExistingNodeId_Replaces()
        {
            List<PeerEntry> current = new List<PeerEntry> { Peer("macmini", 50) };

            List<PeerEntry> result = PeerListOps.Add(current, Peer("macmini", 70));

            Assert.Single(result);
            Assert.Equal(70, result[0].Priority);
        }

        [Fact]
        public void Remove_ExistingNodeId_Drops()
        {
            List<PeerEntry> current = new List<PeerEntry> { Peer("rpi5", 100), Peer("macmini", 50) };

            List<PeerEntry> result = PeerListOps.Remove(current, "macmini");

            Assert.Single(result);
            Assert.Equal("rpi5", result[0].NodeId);
        }

        [Fact]
        public void Remove_UnknownNodeId_NoChange()
        {
            List<PeerEntry> current = new List<PeerEntry> { Peer("rpi5", 100) };

            List<PeerEntry> result = PeerListOps.Remove(current, "ghost");

            Assert.Single(result);
        }
    }
}
