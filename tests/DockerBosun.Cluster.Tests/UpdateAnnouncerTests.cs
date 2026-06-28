using System.Collections.Generic;
using System.Linq;
using DockerBosun.Cluster;
using DockerBosun.Core.Models;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class UpdateAnnouncerTests
    {
        private static NodeUpdates Node(string id, params string[] containerNames)
        {
            List<ImageUpdate> updates = containerNames
                .Select(name => new ImageUpdate
                {
                    ContainerId = name + "-id",
                    ContainerName = name,
                    Image = "img:" + name,
                    StackName = name,
                    WorkingDir = "/x/" + name
                })
                .ToList();
            return new NodeUpdates { NodeId = id, IsAlive = true, Updates = updates };
        }

        [Fact]
        public void Diff_FirstRun_AllNew()
        {
            List<NodeUpdates> current = new List<NodeUpdates> { Node("rpi5", "web", "db") };

            UpdateAnnouncer.AnnouncementDiff diff = UpdateAnnouncer.Diff(current, new HashSet<string>());

            Assert.Equal(2, diff.New.Count);
            Assert.Equal(2, diff.CurrentKeys.Count);
        }

        [Fact]
        public void Diff_SameSet_NoneNew()
        {
            List<NodeUpdates> current = new List<NodeUpdates> { Node("rpi5", "web") };
            UpdateAnnouncer.AnnouncementDiff first = UpdateAnnouncer.Diff(current, new HashSet<string>());

            UpdateAnnouncer.AnnouncementDiff second = UpdateAnnouncer.Diff(current, first.CurrentKeys);

            Assert.Empty(second.New);
        }

        [Fact]
        public void Diff_NewUpdateAppears_OnlyNewReturned()
        {
            List<NodeUpdates> first = new List<NodeUpdates> { Node("rpi5", "web") };
            UpdateAnnouncer.AnnouncementDiff firstDiff = UpdateAnnouncer.Diff(first, new HashSet<string>());

            List<NodeUpdates> second = new List<NodeUpdates> { Node("rpi5", "web", "db") };
            UpdateAnnouncer.AnnouncementDiff secondDiff = UpdateAnnouncer.Diff(second, firstDiff.CurrentKeys);

            UpdateAnnouncer.NodeUpdate only = Assert.Single(secondDiff.New);
            Assert.Equal("db", only.Update.ContainerName);
        }

        [Fact]
        public void Diff_DisappearedThenReappears_AnnouncedAgain()
        {
            List<NodeUpdates> first = new List<NodeUpdates> { Node("rpi5", "web") };
            UpdateAnnouncer.AnnouncementDiff d1 = UpdateAnnouncer.Diff(first, new HashSet<string>());

            // web resolved (upgraded) -> gone this cycle
            List<NodeUpdates> second = new List<NodeUpdates> { Node("rpi5") };
            UpdateAnnouncer.AnnouncementDiff d2 = UpdateAnnouncer.Diff(second, d1.CurrentKeys);

            // web reappears (new version) -> announced again
            List<NodeUpdates> third = new List<NodeUpdates> { Node("rpi5", "web") };
            UpdateAnnouncer.AnnouncementDiff d3 = UpdateAnnouncer.Diff(third, d2.CurrentKeys);

            Assert.Single(d3.New);
        }
    }
}
