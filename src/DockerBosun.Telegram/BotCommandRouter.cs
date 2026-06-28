using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram.Models;

namespace DockerBosun.Telegram
{
    /// <summary>Routes commands and callbacks to fleet operations and Telegram responses.</summary>
    public sealed class BotCommandRouter
    {
        private readonly IFleetService _fleet;
        private readonly IClusterView _cluster;
        private readonly IPeerManager _peers;
        private readonly ITelegramGateway _gateway;
        private readonly UserAuthorizer _authorizer;

        public BotCommandRouter(
            IFleetService fleet,
            IClusterView cluster,
            IPeerManager peers,
            ITelegramGateway gateway,
            UserAuthorizer authorizer)
        {
            _fleet = fleet;
            _cluster = cluster;
            _peers = peers;
            _gateway = gateway;
            _authorizer = authorizer;
        }

        public async Task HandleCommandAsync(long userId, long chatId, string command, CancellationToken ct)
        {
            if (!_authorizer.IsAuthorized(userId))
            {
                return;
            }

            string trimmed = command.TrimStart('/');
            int space = trimmed.IndexOf(' ');
            string verb = (space < 0 ? trimmed : trimmed.Substring(0, space)).ToLowerInvariant();
            string argument = space < 0 ? string.Empty : trimmed.Substring(space + 1).Trim();

            switch (verb)
            {
                case "start":
                    await _gateway.SendTextAsync(chatId, MessageFormatter.Welcome(), KeyboardBuilder.MainMenu(), ct);
                    break;
                case "list":
                    IReadOnlyList<NodeContainers> snapshot = await _fleet.SnapshotAsync(ct);
                    await _gateway.SendTextAsync(chatId, MessageFormatter.FormatFleet(snapshot), null, ct);
                    break;
                case "run":
                    await OfferFleetAsync(chatId, "start", c => c.State != ContainerState.Running,
                        "Pick a container to start", "No stopped containers.", ct);
                    break;
                case "stop":
                    await OfferFleetAsync(chatId, "stop", c => c.State == ContainerState.Running,
                        "Pick a container to stop", "No running containers.", ct);
                    break;
                case "restart":
                    await OfferFleetAsync(chatId, "restart", c => c.State == ContainerState.Running,
                        "Pick a container to restart", "No running containers.", ct);
                    break;
                case "info":
                    await OfferFleetAsync(chatId, "info", c => true,
                        "Pick a container for details", "No containers.", ct);
                    break;
                case "update":
                    IReadOnlyList<NodeUpdates> updateSnapshot = await _fleet.CheckUpdatesAsync(ct);
                    await _gateway.SendTextAsync(chatId, MessageFormatter.FormatUpdates(updateSnapshot), null, ct);
                    break;
                case "upgrade":
                    await OfferUpgradeAsync(chatId, ct);
                    break;
                case "upgradeall":
                    await UpgradeAllAsync(chatId, ct);
                    break;
                case "cluster":
                    await _gateway.SendTextAsync(chatId, MessageFormatter.FormatCluster(_cluster.Current()), null, ct);
                    break;
                case "nodes":
                    ClusterSnapshot nodesSnapshot = _cluster.Current();
                    IReadOnlyList<NodeContainers> nodesFleet = await _fleet.SnapshotAsync(ct);
                    await _gateway.SendTextAsync(chatId, MessageFormatter.FormatNodes(nodesSnapshot, nodesFleet), null, ct);
                    break;
                case "addnode":
                    await AddNodeAsync(chatId, argument, ct);
                    break;
                case "removenode":
                    IReadOnlyList<PeerEntry> peers = _peers.Peers();
                    if (peers.Count == 0)
                    {
                        await _gateway.SendTextAsync(chatId, "No peers to remove.", null, ct);
                    }
                    else
                    {
                        await _gateway.SendTextAsync(chatId, "Pick a peer to remove", KeyboardBuilder.RemoveNodeList(peers), ct);
                    }
                    break;
                default:
                    await _gateway.SendTextAsync(chatId, "Unknown command.", null, ct);
                    break;
            }
        }

        public async Task HandleCallbackAsync(long userId, string callbackId, long chatId, string data, CancellationToken ct)
        {
            if (!_authorizer.IsAuthorized(userId))
            {
                await _gateway.AnswerCallbackAsync(callbackId, "Not authorized.", ct);
                return;
            }

            CallbackTarget target = CallbackData.Decode(data);

            if (target.IsCommand)
            {
                await HandleCommandAsync(userId, chatId, target.Action, ct);
                await _gateway.AnswerCallbackAsync(callbackId, null, ct);
                return;
            }

            string nodeId = target.NodeId!;
            string containerId = target.ContainerId!;

            switch (target.Action)
            {
                case "start":
                    await RunActionAsync(callbackId, nodeId, FleetAction.Start, containerId, "Started.", ct);
                    break;
                case "stop":
                    await RunActionAsync(callbackId, nodeId, FleetAction.Stop, containerId, "Stopped.", ct);
                    break;
                case "restart":
                    await RunActionAsync(callbackId, nodeId, FleetAction.Restart, containerId, "Restarted.", ct);
                    break;
                case "info":
                    try
                    {
                        ContainerInfo? container = await _fleet.InspectAsync(nodeId, containerId, ct);
                        if (container is null)
                        {
                            await _gateway.AnswerCallbackAsync(callbackId, "Container not found.", ct);
                        }
                        else
                        {
                            await _gateway.SendTextAsync(chatId, MessageFormatter.FormatInfo(container), null, ct);
                            await _gateway.AnswerCallbackAsync(callbackId, null, ct);
                        }
                    }
                    catch (Exception ex)
                    {
                        await _gateway.AnswerCallbackAsync(callbackId, "Failed: " + ex.Message, ct);
                    }
                    break;
                case "upgrade":
                    await _gateway.AnswerCallbackAsync(callbackId, "Upgrading " + containerId + "…", ct);
                    try
                    {
                        await _fleet.UpgradeStackAsync(nodeId, containerId, ct);
                        await _gateway.SendTextAsync(chatId, "✅ Upgraded " + containerId + " on " + nodeId + ".", null, ct);
                    }
                    catch (Exception ex)
                    {
                        await _gateway.SendTextAsync(chatId, "❌ Upgrade of " + containerId + " on " + nodeId + " failed: " + ex.Message, null, ct);
                    }
                    break;
                case "removenode":
                    try
                    {
                        await _peers.RemovePeerAsync(nodeId, ct);
                        await _gateway.AnswerCallbackAsync(callbackId, "Removed node " + nodeId + ".", ct);
                    }
                    catch (Exception ex)
                    {
                        await _gateway.AnswerCallbackAsync(callbackId, "Failed: " + ex.Message, ct);
                    }
                    break;
                default:
                    await _gateway.AnswerCallbackAsync(callbackId, "Unknown action.", ct);
                    break;
            }
        }

        private async Task RunActionAsync(string callbackId, string nodeId, FleetAction action, string containerId, string ok, CancellationToken ct)
        {
            try
            {
                await _fleet.ActionAsync(nodeId, action, containerId, ct);
                await _gateway.AnswerCallbackAsync(callbackId, ok, ct);
            }
            catch (Exception ex)
            {
                await _gateway.AnswerCallbackAsync(callbackId, "Failed: " + ex.Message, ct);
            }
        }

        private async Task AddNodeAsync(long chatId, string argument, CancellationToken ct)
        {
            string[] parts = argument.Split(':');
            if (parts.Length != 2 || parts[0].Length == 0 || !int.TryParse(parts[1], out int port))
            {
                await _gateway.SendTextAsync(chatId, "Usage: /addnode <host>:<port>", null, ct);
                return;
            }

            try
            {
                string nodeId = await _peers.AddPeerAsync(parts[0], port, ct);
                await _gateway.SendTextAsync(chatId, "Added node " + nodeId + ".", null, ct);
            }
            catch (Exception ex)
            {
                await _gateway.SendTextAsync(chatId, "Failed: " + ex.Message, null, ct);
            }
        }

        private async Task OfferUpgradeAsync(long chatId, CancellationToken ct)
        {
            IReadOnlyList<NodeUpdates> snapshot = await _fleet.CheckUpdatesAsync(ct);
            bool anyUpgradable = snapshot.Any(node => node.Updates.Any(update => update.StackName is not null));
            if (!anyUpgradable)
            {
                await _gateway.SendTextAsync(chatId, "Nothing to upgrade.", null, ct);
                return;
            }

            await _gateway.SendTextAsync(chatId, "Pick a stack to upgrade", KeyboardBuilder.UpgradeList(snapshot), ct);
        }

        private async Task UpgradeAllAsync(long chatId, CancellationToken ct)
        {
            IReadOnlyList<NodeUpdates> snapshot = await _fleet.CheckUpdatesAsync(ct);
            List<(string NodeId, string StackName)> targets = new List<(string, string)>();
            HashSet<string> seen = new HashSet<string>();
            foreach (NodeUpdates node in snapshot)
            {
                foreach (ImageUpdate update in node.Updates)
                {
                    if (update.StackName is null)
                    {
                        continue;
                    }

                    string key = node.NodeId + "/" + update.StackName;
                    if (seen.Add(key))
                    {
                        targets.Add((node.NodeId, update.StackName));
                    }
                }
            }

            if (targets.Count == 0)
            {
                await _gateway.SendTextAsync(chatId, "Nothing to upgrade.", null, ct);
                return;
            }

            StringBuilder summary = new StringBuilder();
            summary.AppendLine("Upgrade results:");
            foreach ((string nodeId, string stackName) in targets)
            {
                try
                {
                    await _fleet.UpgradeStackAsync(nodeId, stackName, ct);
                    summary.AppendLine("✅ " + stackName + " @" + nodeId);
                }
                catch (Exception ex)
                {
                    summary.AppendLine("❌ " + stackName + " @" + nodeId + ": " + ex.Message);
                }
            }

            await _gateway.SendTextAsync(chatId, summary.ToString().TrimEnd(), null, ct);
        }

        private async Task OfferFleetAsync(
            long chatId,
            string action,
            Func<ContainerInfo, bool> predicate,
            string prompt,
            string emptyMessage,
            CancellationToken ct)
        {
            IReadOnlyList<NodeContainers> snapshot = await _fleet.SnapshotAsync(ct);
            List<NodeButtonItem> items = new List<NodeButtonItem>();
            foreach (NodeContainers node in snapshot)
            {
                if (!node.IsAlive)
                {
                    continue;
                }

                foreach (ContainerInfo container in AllContainers(node.Containers))
                {
                    if (predicate(container))
                    {
                        items.Add(new NodeButtonItem { NodeId = node.NodeId, Container = container });
                    }
                }
            }

            if (items.Count == 0)
            {
                await _gateway.SendTextAsync(chatId, emptyMessage, null, ct);
                return;
            }

            await _gateway.SendTextAsync(chatId, prompt, KeyboardBuilder.FleetActionList(action, items), ct);
        }

        private static IEnumerable<ContainerInfo> AllContainers(GroupedContainers grouped)
        {
            return grouped.Stacks.SelectMany(s => s.Containers).Concat(grouped.Standalone);
        }
    }
}
