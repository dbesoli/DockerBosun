using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Docker.DotNet;
using Docker.DotNet.Models;
using DockerBosun.Cluster;
using DockerBosun.Core.Models;
using Microsoft.Extensions.Logging;

namespace DockerBosun.Host
{
    /// <summary>Streams local container events from the Docker engine and maps them to ContainerEvent.</summary>
    public sealed class DockerEventSource : IDockerEventSource
    {
        private readonly DockerClient _client;
        private readonly string _nodeId;
        private readonly ILogger<DockerEventSource> _logger;

        public DockerEventSource(DockerClient client, string nodeId, ILogger<DockerEventSource> logger)
        {
            _client = client;
            _nodeId = nodeId;
            _logger = logger;
        }

        public async Task WatchAsync(Func<ContainerEvent, Task> onEvent, CancellationToken ct)
        {
            Progress<Message> progress = new Progress<Message>(message =>
            {
                if (!string.Equals(message.Type, "container", StringComparison.Ordinal))
                {
                    return;
                }

                ContainerEvent containerEvent = Map(message);
                _ = HandleSafelyAsync(onEvent, containerEvent);
            });

            ContainerEventsParameters parameters = new ContainerEventsParameters
            {
                Filters = new Dictionary<string, IDictionary<string, bool>>
                {
                    ["type"] = new Dictionary<string, bool> { ["container"] = true }
                }
            };
            await _client.System.MonitorEventsAsync(parameters, progress, ct);
        }

        private async Task HandleSafelyAsync(Func<ContainerEvent, Task> onEvent, ContainerEvent containerEvent)
        {
            try
            {
                await onEvent(containerEvent);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Event handler failed for {Container} {Action}.", containerEvent.ContainerName, containerEvent.Action);
            }
        }

        private ContainerEvent Map(Message message)
        {
            string containerName = string.Empty;
            string? image = message.From;

            if (message.Actor?.Attributes is IDictionary<string, string> attributes)
            {
                if (attributes.TryGetValue("name", out string? name))
                {
                    containerName = name;
                }

                if (attributes.TryGetValue("image", out string? attrImage) && !string.IsNullOrEmpty(attrImage))
                {
                    image = attrImage;
                }
            }

            return new ContainerEvent
            {
                NodeId = _nodeId,
                ContainerName = containerName,
                Action = message.Action ?? string.Empty,
                Image = string.IsNullOrEmpty(image) ? null : image
            };
        }
    }
}
