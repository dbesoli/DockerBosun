using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Periodically checks the fleet for image updates (leader only) and notifies the user
    /// about newly-appeared updates.</summary>
    public sealed class UpdateMonitor : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(2);

        private readonly IFleetService _fleet;
        private readonly IClusterView _cluster;
        private readonly NodeIdentity _identity;
        private readonly IConfigStore _configStore;
        private readonly ITelegramGateway _gateway;
        private readonly ILogger<UpdateMonitor> _logger;
        private readonly HashSet<string> _announced = new HashSet<string>();

        public UpdateMonitor(
            IFleetService fleet,
            IClusterView cluster,
            NodeIdentity identity,
            IConfigStore configStore,
            ITelegramGateway gateway,
            ILogger<UpdateMonitor> logger)
        {
            _fleet = fleet;
            _cluster = cluster;
            _identity = identity;
            _configStore = configStore;
            _gateway = gateway;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(InitialDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                ClusterFile config = _configStore.Load();
                if (config.UpdateCheck.Enabled && IsLeader())
                {
                    await CheckOnceAsync(stoppingToken);
                }

                TimeSpan interval = TimeSpan.FromHours(config.UpdateCheck.IntervalHours <= 0 ? 72 : config.UpdateCheck.IntervalHours);
                try
                {
                    await Task.Delay(interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private bool IsLeader()
        {
            return _cluster.Current().LeaderId == _identity.NodeId;
        }

        private async Task CheckOnceAsync(CancellationToken ct)
        {
            try
            {
                IReadOnlyList<NodeUpdates> updates = await _fleet.CheckUpdatesAsync(ct);
                UpdateAnnouncer.AnnouncementDiff diff = UpdateAnnouncer.Diff(updates, _announced);

                _announced.Clear();
                foreach (string key in diff.CurrentKeys)
                {
                    _announced.Add(key);
                }

                if (diff.New.Count > 0)
                {
                    await _gateway.SendTextAsync(_identity.AllowedUserId, Format(diff.New), null, ct);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Update check failed.");
            }
        }

        private static string Format(IReadOnlyList<UpdateAnnouncer.NodeUpdate> updates)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("⬆️ New updates available:");
            foreach (UpdateAnnouncer.NodeUpdate item in updates)
            {
                builder.AppendLine("• " + item.Update.ContainerName + " on " + item.NodeId + " (" + item.Update.Image + ")");
            }

            return builder.ToString().TrimEnd();
        }
    }
}
