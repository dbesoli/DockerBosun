using System.Collections.Generic;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using Xunit;

namespace DockerBosun.Cluster.Tests
{
    public class RpcMappersTests
    {
        [Fact]
        public void Container_RoundTrips_AllFields()
        {
            ContainerInfo model = new ContainerInfo
            {
                Id = "abc123",
                Name = "web",
                Image = "nginx:1.0",
                ImageDigest = "sha256:dead",
                State = ContainerState.Running,
                StatusText = "Up 2 hours",
                StackName = "blog",
                ServiceName = "web",
                WorkingDir = "/home/user/docker/blog",
                Labels = new Dictionary<string, string> { ["k"] = "v" }
            };

            ContainerInfo back = RpcMappers.ToModel(RpcMappers.ToDto(model));

            Assert.Equal(model.Id, back.Id);
            Assert.Equal(model.Name, back.Name);
            Assert.Equal(model.Image, back.Image);
            Assert.Equal(model.ImageDigest, back.ImageDigest);
            Assert.Equal(model.State, back.State);
            Assert.Equal(model.StatusText, back.StatusText);
            Assert.Equal(model.StackName, back.StackName);
            Assert.Equal(model.ServiceName, back.ServiceName);
            Assert.Equal(model.WorkingDir, back.WorkingDir);
            Assert.Equal("v", back.Labels["k"]);
        }

        [Fact]
        public void Container_UnknownState_FallsBackToUnknown()
        {
            ContainerDto dto = new ContainerDto { Id = "x", Name = "x", Image = "x", State = "not-a-state", StatusText = "s" };
            ContainerInfo back = RpcMappers.ToModel(dto);
            Assert.Equal(ContainerState.Unknown, back.State);
        }

        [Fact]
        public void GroupedContainers_RoundTrips_StacksAndStandalone()
        {
            GroupedContainers model = new GroupedContainers
            {
                Stacks = new List<StackInfo>
                {
                    new StackInfo
                    {
                        Name = "blog",
                        WorkingDir = "/x/blog",
                        Containers = new List<ContainerInfo>
                        {
                            new ContainerInfo { Id = "a", Name = "web", Image = "i", State = ContainerState.Running, StatusText = "s", Labels = new Dictionary<string, string>() }
                        }
                    }
                },
                Standalone = new List<ContainerInfo>
                {
                    new ContainerInfo { Id = "b", Name = "portainer", Image = "i", State = ContainerState.Exited, StatusText = "s", Labels = new Dictionary<string, string>() }
                }
            };

            GroupedContainers back = RpcMappers.ToModel(RpcMappers.ToMessage(model));

            Assert.Single(back.Stacks);
            Assert.Equal("blog", back.Stacks[0].Name);
            Assert.Equal("/x/blog", back.Stacks[0].WorkingDir);
            Assert.Equal("web", back.Stacks[0].Containers[0].Name);
            Assert.Single(back.Standalone);
            Assert.Equal("portainer", back.Standalone[0].Name);
            Assert.Equal(ContainerState.Exited, back.Standalone[0].State);
        }

        [Fact]
        public void Peers_RoundTrip()
        {
            List<PeerEntry> peers = new List<PeerEntry>
            {
                new PeerEntry { NodeId = "rpi5", Host = "192.168.1.10", Port = 9100, Priority = 100 }
            };

            List<PeerEntry> back = RpcMappers.ToModel(RpcMappers.ToMessage(peers));

            Assert.Single(back);
            Assert.Equal("rpi5", back[0].NodeId);
            Assert.Equal("192.168.1.10", back[0].Host);
            Assert.Equal(9100, back[0].Port);
            Assert.Equal(100, back[0].Priority);
        }

        [Fact]
        public void Updates_RoundTrip()
        {
            List<ImageUpdate> updates = new List<ImageUpdate>
            {
                new ImageUpdate { ContainerId = "c1", ContainerName = "web", Image = "nginx:latest", StackName = "blog", WorkingDir = "/x/blog" },
                new ImageUpdate { ContainerId = "c2", ContainerName = "solo", Image = "img:1", StackName = null, WorkingDir = null }
            };

            List<ImageUpdate> back = RpcMappers.ToModel(RpcMappers.ToMessage(updates));

            Assert.Equal(2, back.Count);
            Assert.Equal("web", back[0].ContainerName);
            Assert.Equal("blog", back[0].StackName);
            Assert.Equal("/x/blog", back[0].WorkingDir);
            Assert.Null(back[1].StackName);
            Assert.Equal("img:1", back[1].Image);
        }

        [Fact]
        public void ContainerEvent_RoundTrip()
        {
            ContainerEvent ev = new ContainerEvent { NodeId = "rpi5", ContainerName = "web", Action = "die", Image = "nginx:latest" };

            ContainerEvent back = RpcMappers.ToModel(RpcMappers.ToMessage(ev));

            Assert.Equal("rpi5", back.NodeId);
            Assert.Equal("web", back.ContainerName);
            Assert.Equal("die", back.Action);
            Assert.Equal("nginx:latest", back.Image);
        }
    }
}
