using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Models;
using DockerBosun.Telegram;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public class MessageFormatterTests
    {
        private static ContainerInfo Container(string name, ContainerState state, string? stack = null, string? service = null)
        {
            return new ContainerInfo
            {
                Id = name + "-id",
                Name = name,
                Image = "img:1.0",
                State = state,
                StatusText = "Up 2 hours",
                StackName = stack,
                ServiceName = service,
                Labels = new Dictionary<string, string>()
            };
        }

        private static NodeContainers Node(string id, bool alive, params ContainerInfo[] standalone)
        {
            return new NodeContainers
            {
                NodeId = id,
                IsAlive = alive,
                Containers = new GroupedContainers
                {
                    Stacks = new List<StackInfo>(),
                    Standalone = new List<ContainerInfo>(standalone)
                }
            };
        }

        [Fact]
        public void FormatEvent_ContainsActionContainerAndNode()
        {
            ContainerEvent ev = new ContainerEvent { NodeId = "rpi5", ContainerName = "web", Action = "die", Image = "nginx:latest" };

            string text = MessageFormatter.FormatEvent(ev);

            Assert.Contains("die", text);
            Assert.Contains("web", text);
            Assert.Contains("rpi5", text);
        }

        [Fact]
        public void Welcome_MentionsBotNameAndClusterCommands()
        {
            string text = MessageFormatter.Welcome();
            Assert.Contains("DockerBosun", text);
            Assert.Contains("/cluster", text);
        }

        [Fact]
        public void Icon_MapsStatesToExpectedSymbols()
        {
            Assert.Equal("🟢", MessageFormatter.Icon(ContainerState.Running));
            Assert.Equal("🔴", MessageFormatter.Icon(ContainerState.Exited));
            Assert.Equal("🔴", MessageFormatter.Icon(ContainerState.Dead));
            Assert.Equal("🟡", MessageFormatter.Icon(ContainerState.Restarting));
            Assert.Equal("🟡", MessageFormatter.Icon(ContainerState.Paused));
            Assert.Equal("⚪", MessageFormatter.Icon(ContainerState.Created));
        }

        [Fact]
        public void FormatFleet_ShowsOfflineNodeAndContainersForAliveNode()
        {
            List<NodeContainers> nodes = new List<NodeContainers>
            {
                Node("nodeA", true, Container("web", ContainerState.Running)),
                Node("nodeB", false)
            };

            string text = MessageFormatter.FormatFleet(nodes);

            Assert.Contains("nodeA", text);
            Assert.Contains("web (running)", text);
            Assert.Contains("nodeB", text);
            Assert.Contains("(offline)", text);
        }

        [Fact]
        public void FormatFleet_EmptyNodes_ReturnsNoNodesMessage()
        {
            string text = MessageFormatter.FormatFleet(new List<NodeContainers>());
            Assert.Contains("No nodes", text);
        }

        [Fact]
        public void FormatCluster_ShowsLeaderIdAndCounts()
        {
            ClusterSnapshot snapshot = new ClusterSnapshot
            {
                LeaderId = "macmini",
                Nodes = new List<NodeView>
                {
                    new NodeView { NodeId = "macmini", Host = "h1", Port = 9100, Priority = 1, IsAlive = true, Role = NodeRole.Leader },
                    new NodeView { NodeId = "rpi5",    Host = "h2", Port = 9100, Priority = 2, IsAlive = true, Role = NodeRole.Follower },
                    new NodeView { NodeId = "rpi4",    Host = "h3", Port = 9100, Priority = 3, IsAlive = false, Role = NodeRole.Follower }
                }
            };

            string text = MessageFormatter.FormatCluster(snapshot);

            Assert.Contains("macmini", text);
            Assert.Contains("Alive nodes: 2", text);
            Assert.Contains("Followers: 1", text);
        }

        [Fact]
        public void FormatNodes_ListsEachNodeWithRoleStatusAndContainerCount()
        {
            ClusterSnapshot snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView>
                {
                    new NodeView { NodeId = "rpi5",    Host = "h1", Port = 9100, Priority = 1, IsAlive = true,  Role = NodeRole.Leader },
                    new NodeView { NodeId = "macmini", Host = "h2", Port = 9100, Priority = 2, IsAlive = true,  Role = NodeRole.Follower }
                }
            };

            // rpi5 has 1 stack container + 1 standalone = 2; macmini has 0
            List<NodeContainers> fleet = new List<NodeContainers>
            {
                new NodeContainers
                {
                    NodeId = "rpi5",
                    IsAlive = true,
                    Containers = new GroupedContainers
                    {
                        Stacks = new List<StackInfo>
                        {
                            new StackInfo
                            {
                                Name = "s",
                                WorkingDir = null,
                                Containers = new List<ContainerInfo>
                                {
                                    Container("stack-c", ContainerState.Running, "s")
                                }
                            }
                        },
                        Standalone = new List<ContainerInfo>
                        {
                            Container("standalone-c", ContainerState.Running)
                        }
                    }
                },
                new NodeContainers
                {
                    NodeId = "macmini",
                    IsAlive = true,
                    Containers = new GroupedContainers
                    {
                        Stacks = new List<StackInfo>(),
                        Standalone = new List<ContainerInfo>()
                    }
                }
            };

            string text = MessageFormatter.FormatNodes(snapshot, fleet);

            Assert.Contains("rpi5", text);
            Assert.Contains("leader", text);
            Assert.Contains("online", text);
            Assert.Contains("2 containers", text);
            Assert.Contains("macmini", text);
            Assert.Contains("follower", text);
            Assert.Contains("0 containers", text);
        }

        [Fact]
        public void FormatNodes_EmptySnapshot_ReturnsNoNodesMessage()
        {
            ClusterSnapshot snapshot = new ClusterSnapshot
            {
                LeaderId = string.Empty,
                Nodes = new List<NodeView>()
            };

            string text = MessageFormatter.FormatNodes(snapshot, new List<NodeContainers>());
            Assert.Contains("No nodes", text);
        }

        [Fact]
        public void FormatInfo_ShowsKeyFields()
        {
            ContainerInfo container = Container("web", ContainerState.Running, "blog", "web");
            string text = MessageFormatter.FormatInfo(container);

            Assert.Contains("web", text);
            Assert.Contains("running", text);
            Assert.Contains("img:1.0", text);
            Assert.Contains("blog", text);
            Assert.Contains("Up 2 hours", text);
        }

        [Fact]
        public void FormatInfo_NoStack_ShowsDash()
        {
            ContainerInfo container = Container("portainer", ContainerState.Running, null, null);
            string text = MessageFormatter.FormatInfo(container);
            Assert.Contains("—", text);
        }

        private static NodeUpdates UpdNode(string id, params ImageUpdate[] u) =>
            new NodeUpdates { NodeId = id, IsAlive = true, Updates = u.ToList() };

        private static ImageUpdate Upd(string name, string? stack) =>
            new ImageUpdate { ContainerId = name + "-id", ContainerName = name, Image = "img:1", StackName = stack, WorkingDir = stack is null ? null : "/x/" + stack };

        [Fact]
        public void FormatUpdates_NoUpdates_SaysUpToDate()
        {
            string text = MessageFormatter.FormatUpdates(new List<NodeUpdates>());
            Assert.Contains("up to date", text);
        }

        [Fact]
        public void FormatUpdates_ListsUpdatesPerNode()
        {
            List<NodeUpdates> nodes = new List<NodeUpdates>
            {
                UpdNode("rpi5", Upd("blog-web", "blog"), Upd("portainer", null))
            };

            string text = MessageFormatter.FormatUpdates(nodes);

            Assert.Contains("blog", text);
            Assert.Contains("stack: blog", text);
            Assert.Contains("standalone", text);
        }
    }
}
