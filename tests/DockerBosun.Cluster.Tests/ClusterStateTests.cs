using System;
using System.Collections.Generic;
using DockerBosun.Cluster;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using System.Linq;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class ClusterStateTests
    {
        private static PeerEntry Peer(string id, int priority)
        {
            return new PeerEntry { NodeId = id, Host = "10.0.0.1", Port = 9100, Priority = priority };
        }

        private static ClusterState Build()
        {
            List<PeerEntry> peers = new List<PeerEntry> { Peer("macmini", 50) };
            return new ClusterState("rpi5", 100, peers, TimeSpan.FromSeconds(15));
        }

        [Fact]
        public void Snapshot_SelfAlwaysAlive_PeerDeadUntilHeartbeat()
        {
            ClusterState state = Build();
            DateTimeOffset now = new DateTimeOffset(2026, 6, 27, 12, 0, 0, TimeSpan.Zero);

            ClusterSnapshot snapshot = state.Snapshot(now);

            NodeView self = snapshot.Nodes.Single(n => n.NodeId == "rpi5");
            NodeView peer = snapshot.Nodes.Single(n => n.NodeId == "macmini");
            Assert.True(self.IsAlive);
            Assert.False(peer.IsAlive);
            Assert.Equal("rpi5", snapshot.LeaderId);
            Assert.Equal(NodeRole.Leader, self.Role);
        }

        [Fact]
        public void Snapshot_PeerAliveWithinWindow()
        {
            ClusterState state = Build();
            DateTimeOffset t0 = new DateTimeOffset(2026, 6, 27, 12, 0, 0, TimeSpan.Zero);
            state.RecordHeartbeat("macmini", t0);

            ClusterSnapshot snapshot = state.Snapshot(t0.AddSeconds(10));

            Assert.True(snapshot.Nodes.Single(n => n.NodeId == "macmini").IsAlive);
        }

        [Fact]
        public void Snapshot_PeerDeadAfterWindow()
        {
            ClusterState state = Build();
            DateTimeOffset t0 = new DateTimeOffset(2026, 6, 27, 12, 0, 0, TimeSpan.Zero);
            state.RecordHeartbeat("macmini", t0);

            ClusterSnapshot snapshot = state.Snapshot(t0.AddSeconds(20));

            Assert.False(snapshot.Nodes.Single(n => n.NodeId == "macmini").IsAlive);
        }

        [Fact]
        public void IsLeader_FalseWhenHigherPriorityPeerAlive()
        {
            List<PeerEntry> peers = new List<PeerEntry> { Peer("rpi5", 100) };
            ClusterState state = new ClusterState("macmini", 50, peers, TimeSpan.FromSeconds(15));
            DateTimeOffset t0 = new DateTimeOffset(2026, 6, 27, 12, 0, 0, TimeSpan.Zero);
            state.RecordHeartbeat("rpi5", t0);

            Assert.False(state.IsLeader(t0.AddSeconds(5)));
        }

        [Fact]
        public void IsLeader_TrueWhenHigherPriorityPeerDead()
        {
            List<PeerEntry> peers = new List<PeerEntry> { Peer("rpi5", 100) };
            ClusterState state = new ClusterState("macmini", 50, peers, TimeSpan.FromSeconds(15));
            DateTimeOffset t0 = new DateTimeOffset(2026, 6, 27, 12, 0, 0, TimeSpan.Zero);
            state.RecordHeartbeat("rpi5", t0);

            Assert.True(state.IsLeader(t0.AddSeconds(20)));
        }
    }
}
