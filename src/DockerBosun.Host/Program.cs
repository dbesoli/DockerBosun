using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Http;
using Docker.DotNet;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Docker;
using DockerBosun.Telegram;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;

namespace DockerBosun.Host
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            NodeIdentity identity = NodeIdentityLoader.Load(ReadEnvironment());
            string configPath = Environment.GetEnvironmentVariable("BOSUN_CLUSTER_FILE") ?? "cluster.json";
            JsonConfigStore configStore = new JsonConfigStore(configPath);
            ClusterFile clusterFile = configStore.Load();

            builder.WebHost.UseUrls("http://0.0.0.0:" + identity.RpcPort);

            builder.Services.AddSingleton<NodeIdentity>(identity);
            builder.Services.AddSingleton<IConfigStore>(configStore);
            builder.Services.AddSingleton<IClock, SystemClock>();
            builder.Services.AddSingleton<ClusterState>(_ =>
                new ClusterState(identity.NodeId, identity.Priority, clusterFile.Peers, TimeSpan.FromSeconds(15)));

            builder.Services.AddSingleton<DockerClient>(_ => new DockerClientConfiguration().CreateClient());
            builder.Services.AddSingleton<IDockerService>(provider =>
                new DockerService(provider.GetRequiredService<DockerClient>()));
            builder.Services.AddSingleton<ITelegramBotClient>(_ =>
                new TelegramBotClient(identity.TelegramBotToken));
            builder.Services.AddSingleton<UserAuthorizer>(_ =>
                new UserAuthorizer(identity.AllowedUserId));
            builder.Services.AddSingleton<ITelegramGateway, TelegramGatewayAdapter>();

            builder.Services.AddSingleton<IRpcClient>(_ =>
                new HttpRpcClient(new HttpClient { Timeout = TimeSpan.FromSeconds(5) }, identity.SharedToken));

            builder.Services.AddSingleton<IComposeUpgrader, ComposeUpgrader>();
            builder.Services.AddSingleton<UpdateChecker>(provider =>
                new UpdateChecker(
                    new LocalImageDigestSource(provider.GetRequiredService<DockerClient>()),
                    new RemoteImageDigestSource(provider.GetRequiredService<ILogger<RemoteImageDigestSource>>())));

            builder.Services.AddSingleton<LocalNodeClient>(provider =>
                new LocalNodeClient(
                    provider.GetRequiredService<IDockerService>(),
                    provider.GetRequiredService<UpdateChecker>(),
                    provider.GetRequiredService<IComposeUpgrader>(),
                    provider.GetRequiredService<IConfigStore>()));
            builder.Services.AddSingleton<INodeClient>(provider => provider.GetRequiredService<LocalNodeClient>());

            builder.Services.AddSingleton<ClusterService>();
            builder.Services.AddSingleton<IClusterView>(provider => provider.GetRequiredService<ClusterService>());
            builder.Services.AddHostedService(provider => provider.GetRequiredService<ClusterService>());

            builder.Services.AddSingleton<IFleetService>(provider =>
                new FleetService(
                    identity.NodeId,
                    provider.GetRequiredService<INodeClient>(),
                    peer => new RemoteNodeClient(provider.GetRequiredService<IRpcClient>(), peer),
                    provider.GetRequiredService<IClusterView>()));

            builder.Services.AddSingleton<IPeerManager>(provider =>
                new PeerManager(
                    identity,
                    provider.GetRequiredService<IRpcClient>(),
                    provider.GetRequiredService<IConfigStore>(),
                    provider.GetRequiredService<ClusterState>(),
                    provider.GetRequiredService<IClock>(),
                    provider.GetRequiredService<ILogger<PeerManager>>()));

            builder.Services.AddSingleton<BotCommandRouter>();
            builder.Services.AddSingleton<ITelegramReceiver, TelegramReceiver>();
            builder.Services.AddHostedService<LeaderReceiverController>();
            builder.Services.AddHostedService<UpdateMonitor>();
            builder.Services.AddSingleton<IDockerEventSource>(provider =>
                new DockerEventSource(
                    provider.GetRequiredService<DockerClient>(),
                    identity.NodeId,
                    provider.GetRequiredService<ILogger<DockerEventSource>>()));
            builder.Services.AddHostedService<EventMonitor>();

            WebApplication app = builder.Build();
            RpcServer.MapRpcEndpoints(app);
            app.Run();
        }

        private static IReadOnlyDictionary<string, string?> ReadEnvironment()
        {
            Dictionary<string, string?> result = new Dictionary<string, string?>();
            foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
            {
                result[(string)entry.Key] = entry.Value as string;
            }

            return result;
        }
    }
}
