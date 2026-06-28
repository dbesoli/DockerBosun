using System.Collections.Generic;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram.Models;

namespace DockerBosun.Telegram
{
    /// <summary>Builds transport-neutral inline keyboards for the bot. Pure — no I/O.</summary>
    public static class KeyboardBuilder
    {
        public static BotKeyboard MainMenu()
        {
            List<IReadOnlyList<BotButton>> rows = new List<IReadOnlyList<BotButton>>
            {
                new List<BotButton> { new BotButton { Text = "📋 List", CallbackData = "list" } },
                new List<BotButton> { new BotButton { Text = "▶️ Run", CallbackData = "run" } },
                new List<BotButton> { new BotButton { Text = "⏹ Stop", CallbackData = "stop" } },
                new List<BotButton> { new BotButton { Text = "🔄 Restart", CallbackData = "restart" } },
                new List<BotButton> { new BotButton { Text = "ℹ️ Info", CallbackData = "info" } },
                new List<BotButton> { new BotButton { Text = "⬆️ Update", CallbackData = "update" } },
                new List<BotButton> { new BotButton { Text = "🛰 Cluster", CallbackData = "cluster" } },
                new List<BotButton> { new BotButton { Text = "🖥 Nodes", CallbackData = "nodes" } }
            };

            return new BotKeyboard { Rows = rows };
        }

        public static BotKeyboard FleetActionList(string action, IEnumerable<NodeButtonItem> items)
        {
            List<IReadOnlyList<BotButton>> rows = new List<IReadOnlyList<BotButton>>();
            foreach (NodeButtonItem item in items)
            {
                string state = item.Container.State.ToString().ToLowerInvariant();
                string label = item.Container.Name + " (" + state + ") @" + item.NodeId;
                string callback = CallbackData.EncodeAction(item.NodeId, action, ContainerIds.Short(item.Container.Id));
                rows.Add(new List<BotButton> { new BotButton { Text = label, CallbackData = callback } });
            }

            return new BotKeyboard { Rows = rows };
        }

        public static BotKeyboard UpgradeList(System.Collections.Generic.IReadOnlyList<NodeUpdates> nodes)
        {
            List<IReadOnlyList<BotButton>> rows = new List<IReadOnlyList<BotButton>>();
            HashSet<string> seen = new HashSet<string>();
            foreach (NodeUpdates node in nodes)
            {
                foreach (ImageUpdate update in node.Updates)
                {
                    if (update.StackName is null)
                    {
                        continue;
                    }

                    string key = node.NodeId + "/" + update.StackName;
                    if (!seen.Add(key))
                    {
                        continue;
                    }

                    string label = update.StackName + " @" + node.NodeId;
                    string callback = CallbackData.EncodeAction(node.NodeId, "upgrade", update.StackName);
                    rows.Add(new List<BotButton> { new BotButton { Text = label, CallbackData = callback } });
                }
            }

            return new BotKeyboard { Rows = rows };
        }

        public static BotKeyboard RemoveNodeList(IEnumerable<PeerEntry> peers)
        {
            List<IReadOnlyList<BotButton>> rows = new List<IReadOnlyList<BotButton>>();
            foreach (PeerEntry peer in peers)
            {
                string label = peer.NodeId + " (" + peer.Host + ")";
                string callback = CallbackData.EncodeAction(peer.NodeId, "removenode", "-");
                rows.Add(new List<BotButton> { new BotButton { Text = label, CallbackData = callback } });
            }

            return new BotKeyboard { Rows = rows };
        }
    }
}
