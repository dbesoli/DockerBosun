using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram;
using DockerBosun.Telegram.Models;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public class KeyboardBuilderTests
    {
        private static ContainerInfo Container(string id, string name, ContainerState state)
        {
            return new ContainerInfo
            {
                Id = id,
                Name = name,
                Image = "img:latest",
                State = state,
                StatusText = "status",
                Labels = new Dictionary<string, string>()
            };
        }

        private static NodeButtonItem Item(string nodeId, ContainerInfo container)
        {
            return new NodeButtonItem { NodeId = nodeId, Container = container };
        }

        [Fact]
        public void MainMenu_ContainsAllSevenCommandButtons()
        {
            BotKeyboard keyboard = KeyboardBuilder.MainMenu();

            List<string> callbacks = new List<string>();
            foreach (IReadOnlyList<BotButton> row in keyboard.Rows)
            {
                foreach (BotButton button in row)
                {
                    callbacks.Add(button.CallbackData);
                }
            }

            Assert.Contains("list", callbacks);
            Assert.Contains("run", callbacks);
            Assert.Contains("stop", callbacks);
            Assert.Contains("restart", callbacks);
            Assert.Contains("info", callbacks);
            Assert.Contains("cluster", callbacks);
            Assert.Contains("nodes", callbacks);
        }

        [Fact]
        public void FleetActionList_OneRowPerItem_WithNodeActionShortIdCallback()
        {
            List<NodeButtonItem> items = new List<NodeButtonItem>
            {
                Item("nodeA", Container("0123456789abcdef", "web", ContainerState.Running)),
                Item("nodeB", Container("fedcba9876543210", "db", ContainerState.Exited))
            };

            BotKeyboard keyboard = KeyboardBuilder.FleetActionList("stop", items);

            Assert.Equal(2, keyboard.Rows.Count);
            string cb0 = keyboard.Rows[0][0].CallbackData;
            string cb1 = keyboard.Rows[1][0].CallbackData;
            Assert.Equal("nodeA:stop:0123456789ab", cb0);
            Assert.Equal("nodeB:stop:fedcba987654", cb1);
        }

        [Fact]
        public void FleetActionList_LabelContainsAtNode()
        {
            List<NodeButtonItem> items = new List<NodeButtonItem>
            {
                Item("rpi5", Container("abc123abc123abc1", "worker", ContainerState.Running))
            };

            BotKeyboard keyboard = KeyboardBuilder.FleetActionList("restart", items);

            string label = keyboard.Rows[0][0].Text;
            Assert.Contains("@rpi5", label);
        }

        [Fact]
        public void FleetActionList_Empty_ReturnsNoRows()
        {
            BotKeyboard keyboard = KeyboardBuilder.FleetActionList("info", new List<NodeButtonItem>());
            Assert.Empty(keyboard.Rows);
        }

        [Fact]
        public void RemoveNodeList_OneRowPerPeer_WithRemoveNodeCallback()
        {
            List<PeerEntry> peers = new List<PeerEntry>
            {
                new PeerEntry { NodeId = "macmini", Host = "10.0.0.5", Port = 9100 },
                new PeerEntry { NodeId = "rpi4", Host = "10.0.0.6", Port = 9100 }
            };

            BotKeyboard keyboard = KeyboardBuilder.RemoveNodeList(peers);

            Assert.Equal(2, keyboard.Rows.Count);
            List<string> callbacks = keyboard.Rows.SelectMany(r => r).Select(b => b.CallbackData).ToList();
            Assert.Contains("macmini:removenode:-", callbacks);
            Assert.Contains("rpi4:removenode:-", callbacks);
        }

        [Fact]
        public void RemoveNodeList_Empty_ReturnsNoRows()
        {
            BotKeyboard keyboard = KeyboardBuilder.RemoveNodeList(new List<PeerEntry>());
            Assert.Empty(keyboard.Rows);
        }
    }
}
