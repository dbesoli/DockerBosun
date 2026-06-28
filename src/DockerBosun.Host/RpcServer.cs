using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Abstractions;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;
using DockerBosun.Telegram;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DockerBosun.Host
{
    /// <summary>Maps the peer RPC endpoints with shared-token authentication.</summary>
    public static class RpcServer
    {
        private const string TokenHeader = "X-Bosun-Token";

        public static void MapRpcEndpoints(WebApplication app)
        {
            RouteGroupBuilder group = app.MapGroup(string.Empty);

            group.AddEndpointFilter(async (EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
            {
                NodeIdentity identity = context.HttpContext.RequestServices.GetRequiredService<NodeIdentity>();
                string? token = context.HttpContext.Request.Headers[TokenHeader];
                if (token is null || token != identity.SharedToken)
                {
                    return Results.Unauthorized();
                }

                return await next(context);
            });

            group.MapPost("/heartbeat", (HeartbeatMessage message, ClusterState state, IClock clock, NodeIdentity identity) =>
            {
                state.RecordHeartbeat(message.NodeId, clock.UtcNow);
                ClusterSnapshot snapshot = state.Snapshot(clock.UtcNow);
                HeartbeatMessage reply = new HeartbeatMessage
                {
                    NodeId = identity.NodeId,
                    Priority = identity.Priority,
                    LeaderId = snapshot.LeaderId
                };
                return Results.Ok(reply);
            });

            group.MapGet("/containers", async (IDockerService docker, CancellationToken ct) =>
            {
                GroupedContainers grouped = await docker.ListGroupedAsync(ct);
                return Results.Ok(RpcMappers.ToMessage(grouped));
            });

            group.MapPost("/action", async (ActionMessage message, IDockerService docker, CancellationToken ct) =>
            {
                switch (message.Action)
                {
                    case "start":
                        await docker.StartAsync(message.ContainerId, ct);
                        break;
                    case "stop":
                        await docker.StopAsync(message.ContainerId, ct);
                        break;
                    case "restart":
                        await docker.RestartAsync(message.ContainerId, ct);
                        break;
                    default:
                        return Results.BadRequest("Unknown action.");
                }

                return Results.Ok();
            });

            group.MapPost("/peers", (PeersMessage message, ClusterState state, IConfigStore configStore) =>
            {
                List<PeerEntry> peers = RpcMappers.ToModel(message);
                ClusterFile file = configStore.Load();
                file.Peers = peers;
                configStore.Save(file);
                state.SetPeers(peers);
                return Results.Ok();
            });

            group.MapGet("/update-check", async (LocalNodeClient local, CancellationToken ct) =>
            {
                System.Collections.Generic.IReadOnlyList<DockerBosun.Core.Models.ImageUpdate> updates = await local.CheckUpdatesAsync(ct);
                return Results.Ok(RpcMappers.ToMessage(updates));
            });

            group.MapPost("/upgrade", async (UpgradeMessage message, LocalNodeClient local, CancellationToken ct) =>
            {
                await local.UpgradeStackAsync(message.StackName, ct);
                return Results.Ok();
            });

            group.MapPost("/notify", async (NotifyMessage message, ITelegramGateway gateway, NodeIdentity identity, CancellationToken ct) =>
            {
                DockerBosun.Core.Models.ContainerEvent containerEvent = RpcMappers.ToModel(message);
                await gateway.SendTextAsync(identity.AllowedUserId, MessageFormatter.FormatEvent(containerEvent), null, ct);
                return Results.Ok();
            });
        }
    }
}
