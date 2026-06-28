using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram;
using DockerBosun.Telegram.Tests.Fakes;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public class BotCommandRouterTests
    {
        private const long AllowedUser = 42L;
        private const long ChatId = 1000L;

        private static ContainerInfo Container(string id, string name, ContainerState state)
        {
            return new ContainerInfo
            {
                Id = id,
                Name = name,
                Image = "img:1.0",
                State = state,
                StatusText = "status",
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

        private static (BotCommandRouter Router, FakeFleetService Fleet, FakeClusterView Cluster, FakePeerManager Peers, FakeTelegramGateway Gateway) Build()
        {
            FakeFleetService fleet = new FakeFleetService();
            FakeClusterView cluster = new FakeClusterView();
            FakePeerManager peers = new FakePeerManager();
            FakeTelegramGateway gateway = new FakeTelegramGateway();
            UserAuthorizer authorizer = new UserAuthorizer(AllowedUser);
            BotCommandRouter router = new BotCommandRouter(fleet, cluster, peers, gateway, authorizer);
            return (router, fleet, cluster, peers, gateway);
        }

        [Fact]
        public async Task HandleCommand_UnauthorizedUser_DoesNothing()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCommandAsync(99L, ChatId, "/list", CancellationToken.None);

            Assert.Empty(gateway.Sent);
            Assert.Empty(gateway.Answered);
        }

        [Fact]
        public async Task HandleCommand_Start_SendsWelcomeWithKeyboard()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCommandAsync(AllowedUser, ChatId, "/start", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("DockerBosun", message.Text);
            Assert.NotNull(message.Keyboard);
        }

        [Fact]
        public async Task HandleCommand_List_SendsFleetWithContainersFromMultipleNodes()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("nodeA", true, Container("aaa111aaa111", "web", ContainerState.Running)));
            fleet.Nodes.Add(Node("nodeB", true, Container("bbb222bbb222", "db", ContainerState.Exited)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/list", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("web", message.Text);
            Assert.Contains("db", message.Text);
        }

        [Fact]
        public async Task HandleCommand_Stop_OffersOnlyRunningAcrossNodes()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("A", true, Container("aaa111aaa111", "web", ContainerState.Running)));
            fleet.Nodes.Add(Node("B", true, Container("bbb222bbb222", "old", ContainerState.Exited)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/stop", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.NotNull(message.Keyboard);
            List<string> callbacks = message.Keyboard!.Rows.SelectMany(r => r).Select(b => b.CallbackData).ToList();
            Assert.Contains("A:stop:aaa111aaa111", callbacks);
            Assert.DoesNotContain("B:stop:bbb222bbb222", callbacks);
        }

        [Fact]
        public async Task HandleCommand_Stop_NoneRunning_SendsMessage()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("A", true, Container("bbb222bbb222", "old", ContainerState.Exited)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/stop", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("No running containers", message.Text);
        }

        [Fact]
        public async Task HandleCommand_Run_OffersOnlyStopped()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("A", true, Container("aaa111aaa111", "web", ContainerState.Running)));
            fleet.Nodes.Add(Node("B", true, Container("bbb222bbb222", "old", ContainerState.Exited)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/run", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.NotNull(message.Keyboard);
            List<string> callbacks = message.Keyboard!.Rows.SelectMany(r => r).Select(b => b.CallbackData).ToList();
            Assert.Contains("B:start:bbb222bbb222", callbacks);
            Assert.DoesNotContain("A:start:aaa111aaa111", callbacks);
        }

        [Fact]
        public async Task HandleCommand_Cluster_SendsClusterStatus()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "macmini",
                Nodes = new List<NodeView>
                {
                    new NodeView { NodeId = "macmini", Host = "h1", Port = 9100, Priority = 1, IsAlive = true, Role = NodeRole.Leader }
                }
            };

            await router.HandleCommandAsync(AllowedUser, ChatId, "/cluster", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("macmini", message.Text);
        }

        [Fact]
        public async Task HandleCommand_Nodes_SendsNodeList()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "macmini",
                Nodes = new List<NodeView>
                {
                    new NodeView { NodeId = "macmini", Host = "h1", Port = 9100, Priority = 1, IsAlive = true, Role = NodeRole.Leader }
                }
            };

            await router.HandleCommandAsync(AllowedUser, ChatId, "/nodes", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("macmini", message.Text);
        }

        [Fact]
        public async Task HandleCommand_Nodes_ShowsContainerCounts()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            cluster.Snapshot = new ClusterSnapshot
            {
                LeaderId = "rpi5",
                Nodes = new List<NodeView>
                {
                    new NodeView { NodeId = "rpi5", Host = "h1", Port = 9100, Priority = 1, IsAlive = true, Role = NodeRole.Leader }
                }
            };
            fleet.Nodes.Add(Node("rpi5", true,
                Container("aaa111aaa111", "web", ContainerState.Running),
                Container("bbb222bbb222", "db", ContainerState.Running)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/nodes", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("2 containers", message.Text);
        }

        [Fact]
        public async Task HandleCommand_AddNode_ValidArg_CallsAddPeer()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            peers.AddResultNodeId = "newnode";

            await router.HandleCommandAsync(AllowedUser, ChatId, "/addnode 10.0.0.5:9100", CancellationToken.None);

            (string host, int port) = Assert.Single(peers.Added);
            Assert.Equal("10.0.0.5", host);
            Assert.Equal(9100, port);
            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("Added node", message.Text);
        }

        [Fact]
        public async Task HandleCommand_AddNode_InvalidArg_SendsUsage()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCommandAsync(AllowedUser, ChatId, "/addnode bogus", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("Usage", message.Text);
        }

        [Fact]
        public async Task HandleCommand_RemoveNode_WithPeers_SendsKeyboard()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            peers.PeerList.Add(new PeerEntry { NodeId = "rpi5", Host = "10.0.0.6", Port = 9100 });

            await router.HandleCommandAsync(AllowedUser, ChatId, "/removenode", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.NotNull(message.Keyboard);
            List<string> callbacks = message.Keyboard!.Rows.SelectMany(r => r).Select(b => b.CallbackData).ToList();
            Assert.Contains("rpi5:removenode:-", callbacks);
        }

        [Fact]
        public async Task HandleCommand_RemoveNode_NoPeers_SendsMessage()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCommandAsync(AllowedUser, ChatId, "/removenode", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("No peers to remove", message.Text);
        }

        [Fact]
        public async Task HandleCallback_Stop_RoutesActionAndAnswers()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(AllowedUser, "cb1", ChatId, "A:stop:aaa111aaa111", CancellationToken.None);

            FleetActionCall call = Assert.Single(fleet.Actions);
            Assert.Equal("A", call.NodeId);
            Assert.Equal(FleetAction.Stop, call.Action);
            Assert.Equal("aaa111aaa111", call.ContainerId);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Equal("Stopped.", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_Start_AnswersStarted()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(AllowedUser, "cb2", ChatId, "A:start:bbb222bbb222", CancellationToken.None);

            FleetActionCall call = Assert.Single(fleet.Actions);
            Assert.Equal(FleetAction.Start, call.Action);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Equal("Started.", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_Restart_AnswersRestarted()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(AllowedUser, "cb3", ChatId, "A:restart:ccc333ccc333", CancellationToken.None);

            FleetActionCall call = Assert.Single(fleet.Actions);
            Assert.Equal(FleetAction.Restart, call.Action);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Equal("Restarted.", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_Info_Found_SendsCardAndAnswersNull()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("nodeX", true, Container("info33info33info3", "web", ContainerState.Running)));

            await router.HandleCallbackAsync(AllowedUser, "cb4", ChatId, "nodeX:info:info33info33", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("web", message.Text);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Null(answered.Text);
        }

        [Fact]
        public async Task HandleCallback_Info_NotFound_AnswersNotFound()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("nodeX", true));

            await router.HandleCallbackAsync(AllowedUser, "cb5", ChatId, "nodeX:info:nope", CancellationToken.None);

            Assert.Empty(gateway.Sent);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Contains("Container not found", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_RemoveNode_CallsRemoveAndAnswers()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(AllowedUser, "cb6", ChatId, "macmini:removenode:-", CancellationToken.None);

            string removed = Assert.Single(peers.Removed);
            Assert.Equal("macmini", removed);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Contains("Removed", answered.Text);
            Assert.Contains("macmini", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_Action_FleetThrows_AnswersFailure()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.ActionException = new System.InvalidOperationException("boom");

            await router.HandleCallbackAsync(AllowedUser, "cb7", ChatId, "A:stop:id", CancellationToken.None);

            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Contains("Failed", answered.Text);
            Assert.Contains("boom", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_UnauthorizedUser_AnswersNotAuthorized()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(99L, "cb8", ChatId, "A:stop:id", CancellationToken.None);

            Assert.Empty(fleet.Actions);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Equal("Not authorized.", answered.Text);
        }

        [Fact]
        public async Task HandleCallback_BareCommandWord_RoutesAsCommand()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("nodeA", true, Container("aaa111aaa111", "web", ContainerState.Running)));

            await router.HandleCallbackAsync(AllowedUser, "cb9", ChatId, "list", CancellationToken.None);

            Assert.Contains(gateway.Sent, m => m.Text.Contains("web"));
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Null(answered.Text);
            Assert.Equal("cb9", answered.CallbackId);
        }

        [Fact]
        public async Task HandleCommand_Unknown_SendsUnknown()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCommandAsync(AllowedUser, ChatId, "/bogus", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("Unknown command", message.Text);
        }

        [Fact]
        public async Task HandleCallback_UnknownAction_AnswersUnknown()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(AllowedUser, "cb10", ChatId, "x:bogus:y", CancellationToken.None);

            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Contains("Unknown action", answered.Text);
        }

        private static NodeUpdates UpdNode(string id, params ImageUpdate[] u) =>
            new NodeUpdates { NodeId = id, IsAlive = true, Updates = u.ToList() };

        private static ImageUpdate Upd(string name, string? stack) =>
            new ImageUpdate { ContainerId = name + "-id", ContainerName = name, Image = "img:1", StackName = stack, WorkingDir = stack is null ? null : "/x/" + stack };

        [Fact]
        public async Task HandleCommand_Update_SendsFormattedUpdates()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.UpdateNodes.Add(UpdNode("rpi5", Upd("blog-web", "blog")));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/update", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("blog-web", message.Text);
            Assert.Contains("stack:", message.Text);
        }

        [Fact]
        public async Task HandleCommand_Upgrade_OffersUpgradableStacks()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.UpdateNodes.Add(UpdNode("rpi5", Upd("blog-web", "blog")));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/upgrade", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.NotNull(message.Keyboard);
            List<string> callbacks = message.Keyboard!.Rows.SelectMany(r => r).Select(b => b.CallbackData).ToList();
            Assert.Contains("rpi5:upgrade:blog", callbacks);
        }

        [Fact]
        public async Task HandleCommand_Upgrade_NothingUpgradable_SendsMessage()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.UpdateNodes.Add(UpdNode("rpi5", Upd("portainer", null)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/upgrade", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("Nothing to upgrade", message.Text);
        }

        [Fact]
        public async Task HandleCommand_UpgradeAll_UpgradesEachStack()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.UpdateNodes.Add(UpdNode("rpi5", Upd("blog-web", "blog")));
            fleet.UpdateNodes.Add(UpdNode("macmini", Upd("db", "db")));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/upgradeall", CancellationToken.None);

            Assert.Contains(fleet.Upgrades, u => u.NodeId == "rpi5" && u.StackName == "blog");
            Assert.Contains(fleet.Upgrades, u => u.NodeId == "macmini" && u.StackName == "db");
            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("✅", message.Text);
        }

        [Fact]
        public async Task HandleCallback_Upgrade_RoutesAndAnswers()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();

            await router.HandleCallbackAsync(AllowedUser, "cb-upg", ChatId, "rpi5:upgrade:blog", CancellationToken.None);

            (string nodeId, string stackName) = Assert.Single(fleet.Upgrades);
            Assert.Equal("rpi5", nodeId);
            Assert.Equal("blog", stackName);
            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.NotNull(answered.Text);
            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("✅ Upgraded", message.Text);
        }

        [Fact]
        public async Task HandleCallback_Upgrade_Fails_SendsFailure()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.UpgradeException = new System.InvalidOperationException("container not found");

            await router.HandleCallbackAsync(AllowedUser, "cb-upg-fail", ChatId, "rpi5:upgrade:blog", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("❌", message.Text);
            Assert.Contains("container not found", message.Text);
        }

        [Fact]
        public async Task HandleCommand_Run_NoneStopped_SendsMessage()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            fleet.Nodes.Add(Node("alive", true, Container("running123", "app", ContainerState.Running)));

            await router.HandleCommandAsync(AllowedUser, ChatId, "/run", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("No stopped containers", message.Text);
        }

        [Fact]
        public async Task HandleCommand_AddNode_ServiceThrows_SendsFailure()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            peers.AddException = new System.InvalidOperationException("boom");

            await router.HandleCommandAsync(AllowedUser, ChatId, "/addnode 10.0.0.5:9100", CancellationToken.None);

            SentMessage message = Assert.Single(gateway.Sent);
            Assert.Contains("Failed", message.Text);
            Assert.Contains("boom", message.Text);
        }

        [Fact]
        public async Task HandleCallback_RemoveNode_ServiceThrows_AnswersFailure()
        {
            (BotCommandRouter router, FakeFleetService fleet, FakeClusterView cluster, FakePeerManager peers, FakeTelegramGateway gateway) = Build();
            peers.RemoveException = new System.InvalidOperationException("boom");

            await router.HandleCallbackAsync(AllowedUser, "cb9", ChatId, "macmini:removenode:-", CancellationToken.None);

            AnsweredCallback answered = Assert.Single(gateway.Answered);
            Assert.Contains("Failed", answered.Text);
        }
    }
}
