using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster.Rpc;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Host
{
    /// <summary>Implements <see cref="IRpcClient"/> over HTTP with a shared-token header.</summary>
    public sealed class HttpRpcClient : IRpcClient
    {
        private const string TokenHeader = "X-Bosun-Token";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly HttpClient _http;
        private readonly string _token;

        public HttpRpcClient(HttpClient http, string token)
        {
            _http = http;
            _token = token;
        }

        public async Task<HeartbeatMessage> SendHeartbeatAsync(PeerEntry peer, HeartbeatMessage self, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Post, peer, "heartbeat");
            request.Content = JsonContent.Create(self, options: JsonOptions);
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            HeartbeatMessage? body = await response.Content.ReadFromJsonAsync<HeartbeatMessage>(JsonOptions, ct);
            return body ?? new HeartbeatMessage();
        }

        public async Task<GroupedContainers> GetContainersAsync(PeerEntry peer, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Get, peer, "containers");
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            ContainersMessage? body = await response.Content.ReadFromJsonAsync<ContainersMessage>(JsonOptions, ct);
            return RpcMappers.ToModel(body ?? new ContainersMessage());
        }

        public async Task SendActionAsync(PeerEntry peer, ActionMessage action, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Post, peer, "action");
            request.Content = JsonContent.Create(action, options: JsonOptions);
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }

        public async Task<ContainerInfo?> InspectAsync(PeerEntry peer, string containerId, CancellationToken ct)
        {
            GroupedContainers grouped = await GetContainersAsync(peer, ct);
            IEnumerable<ContainerInfo> all = grouped.Stacks
                .SelectMany(s => s.Containers)
                .Concat(grouped.Standalone);
            return all.FirstOrDefault(c => c.Id.StartsWith(containerId, StringComparison.Ordinal));
        }

        public async Task SendPeersAsync(PeerEntry peer, PeersMessage peers, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Post, peer, "peers");
            request.Content = JsonContent.Create(peers, options: JsonOptions);
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }

        public async Task<IReadOnlyList<ImageUpdate>> CheckUpdatesAsync(PeerEntry peer, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Get, peer, "update-check");
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            UpdatesMessage? body = await response.Content.ReadFromJsonAsync<UpdatesMessage>(JsonOptions, ct);
            return RpcMappers.ToModel(body ?? new UpdatesMessage());
        }

        public async Task UpgradeStackAsync(PeerEntry peer, UpgradeMessage upgrade, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Post, peer, "upgrade");
            request.Content = JsonContent.Create(upgrade, options: JsonOptions);
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }

        public async Task NotifyAsync(PeerEntry peer, NotifyMessage message, CancellationToken ct)
        {
            using HttpRequestMessage request = Build(HttpMethod.Post, peer, "notify");
            request.Content = JsonContent.Create(message, options: JsonOptions);
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }

        private HttpRequestMessage Build(HttpMethod method, PeerEntry peer, string path)
        {
            string url = "http://" + peer.Host + ":" + peer.Port + "/" + path;
            HttpRequestMessage request = new HttpRequestMessage(method, url);
            request.Headers.Add(TokenHeader, _token);
            return request;
        }
    }
}
