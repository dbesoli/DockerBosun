using System;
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
    /// <summary>Starts/stops the Telegram receiver as this node gains or loses leadership.</summary>
    public sealed class LeaderReceiverController : BackgroundService
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

        private readonly IClusterView _cluster;
        private readonly NodeIdentity _identity;
        private readonly ITelegramReceiver _receiver;
        private readonly ITelegramGateway _gateway;
        private readonly ILogger<LeaderReceiverController> _logger;

        public LeaderReceiverController(
            IClusterView cluster,
            NodeIdentity identity,
            ITelegramReceiver receiver,
            ITelegramGateway gateway,
            ILogger<LeaderReceiverController> logger)
        {
            _cluster = cluster;
            _identity = identity;
            _receiver = receiver;
            _gateway = gateway;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ClusterSnapshot snapshot = _cluster.Current();
                bool isLeader = snapshot.LeaderId == _identity.NodeId;
                ReceiverTransition transition = ReceiverGate.Reconcile(isLeader, _receiver);

                if (transition == ReceiverTransition.Started)
                {
                    try
                    {
                        await _gateway.SetCommandsAsync(BotCommandList.Default(), System.Threading.CancellationToken.None);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to register the Telegram command menu.");
                    }

                    _logger.LogInformation("🔱 {NodeId} took command.", _identity.NodeId);
                }
                else if (transition == ReceiverTransition.Stopped)
                {
                    _logger.LogInformation("{NodeId} stepped down as leader.", _identity.NodeId);
                }

                try
                {
                    await Task.Delay(PollInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            _receiver.Stop();
        }
    }
}
