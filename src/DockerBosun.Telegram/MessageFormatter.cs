using System.Collections.Generic;
using System.Linq;
using System.Text;
using DockerBosun.Core.Models;

namespace DockerBosun.Telegram
{
    /// <summary>Formats bot response text. Pure — no I/O.</summary>
    public static class MessageFormatter
    {
        public static string FormatEvent(ContainerEvent ev)
        {
            string image = ev.Image is null ? string.Empty : " [" + ev.Image + "]";
            return "🔔 " + ev.Action + ": " + ev.ContainerName + " on " + ev.NodeId + image;
        }

        public static string Welcome()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("🔱 DockerBosun");
            builder.AppendLine("Control your Docker fleet from Telegram.");
            builder.AppendLine("Commands: /list /run /stop /restart /info /cluster /nodes /addnode /removenode");
            return builder.ToString().TrimEnd();
        }

        public static string Icon(ContainerState state)
        {
            return state switch
            {
                ContainerState.Running => "🟢",
                ContainerState.Exited => "🔴",
                ContainerState.Dead => "🔴",
                ContainerState.Restarting => "🟡",
                ContainerState.Paused => "🟡",
                _ => "⚪"
            };
        }

        public static string FormatInfo(ContainerInfo container)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(Icon(container.State) + " " + container.Name);
            builder.AppendLine("State: " + container.State.ToString().ToLowerInvariant());
            builder.AppendLine("Image: " + container.Image);
            builder.AppendLine("Stack: " + (container.StackName ?? "—"));
            builder.AppendLine("Service: " + (container.ServiceName ?? "—"));
            builder.AppendLine("Status: " + container.StatusText);
            return builder.ToString().TrimEnd();
        }

        public static string FormatFleet(IReadOnlyList<NodeContainers> nodes)
        {
            if (nodes.Count == 0)
            {
                return "No nodes in the cluster.";
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("📦 Fleet");

            foreach (NodeContainers node in nodes)
            {
                builder.AppendLine();
                if (!node.IsAlive)
                {
                    builder.AppendLine("🖥 " + node.NodeId + " (offline)");
                    continue;
                }

                builder.AppendLine("🖥 " + node.NodeId);
                bool any = false;
                foreach (StackInfo stack in node.Containers.Stacks)
                {
                    builder.AppendLine("  [" + stack.Name + "]");
                    foreach (ContainerInfo container in stack.Containers)
                    {
                        builder.AppendLine("    " + Line(container));
                        any = true;
                    }
                }

                if (node.Containers.Standalone.Count > 0)
                {
                    builder.AppendLine("  [standalone]");
                    foreach (ContainerInfo container in node.Containers.Standalone)
                    {
                        builder.AppendLine("    " + Line(container));
                        any = true;
                    }
                }

                if (!any)
                {
                    builder.AppendLine("  (no containers)");
                }
            }

            return builder.ToString().TrimEnd();
        }

        public static string FormatCluster(ClusterSnapshot snapshot)
        {
            int aliveFollowers = snapshot.Nodes.Count(n => n.IsAlive && n.Role == NodeRole.Follower);
            int aliveTotal = snapshot.Nodes.Count(n => n.IsAlive);
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("🛰 Cluster");
            builder.AppendLine("Leader: " + (snapshot.LeaderId.Length == 0 ? "—" : snapshot.LeaderId));
            builder.AppendLine("Alive nodes: " + aliveTotal);
            builder.AppendLine("Followers: " + aliveFollowers);
            return builder.ToString().TrimEnd();
        }

        public static string FormatNodes(ClusterSnapshot snapshot, IReadOnlyList<NodeContainers> fleet)
        {
            if (snapshot.Nodes.Count == 0)
            {
                return "No nodes in the cluster.";
            }

            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (NodeContainers node in fleet)
            {
                int count = node.Containers.Stacks.Sum(stack => stack.Containers.Count) + node.Containers.Standalone.Count;
                counts[node.NodeId] = count;
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("🖥 Nodes");
            foreach (NodeView node in snapshot.Nodes)
            {
                string alive = node.IsAlive ? "online" : "offline";
                string role = node.Role == NodeRole.Leader ? "leader" : "follower";
                int count = counts.TryGetValue(node.NodeId, out int found) ? found : 0;
                builder.AppendLine(node.NodeId + " — " + role + ", " + alive + ", " + count + " containers");
            }

            return builder.ToString().TrimEnd();
        }

        public static string FormatUpdates(System.Collections.Generic.IReadOnlyList<NodeUpdates> nodes)
        {
            int total = 0;
            foreach (NodeUpdates node in nodes)
            {
                total = total + node.Updates.Count;
            }

            if (total == 0)
            {
                return "✅ The fleet is up to date.";
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.AppendLine("⬆️ Updates available");

            foreach (NodeUpdates node in nodes)
            {
                if (node.Updates.Count == 0)
                {
                    continue;
                }

                builder.AppendLine();
                builder.AppendLine("🖥 " + node.NodeId);
                foreach (ImageUpdate update in node.Updates)
                {
                    if (update.StackName is null)
                    {
                        builder.AppendLine("  • " + update.ContainerName + " (" + update.Image + ") — standalone, upgrade manually");
                    }
                    else
                    {
                        builder.AppendLine("  • " + update.ContainerName + " (" + update.Image + ") — stack: " + update.StackName);
                    }
                }
            }

            return builder.ToString().TrimEnd();
        }

        private static string Line(ContainerInfo container)
        {
            return Icon(container.State) + " " + container.Name + " (" + container.State.ToString().ToLowerInvariant() + ")";
        }
    }
}
