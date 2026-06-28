using System;
using System.Collections.Generic;
using System.Linq;
using DockerBosun.Core.Configuration;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster.Rpc
{
    /// <summary>Pure mappers between domain models and serializable RPC DTOs.</summary>
    public static class RpcMappers
    {
        public static ContainerDto ToDto(ContainerInfo model)
        {
            return new ContainerDto
            {
                Id = model.Id,
                Name = model.Name,
                Image = model.Image,
                ImageDigest = model.ImageDigest,
                State = model.State.ToString(),
                StatusText = model.StatusText,
                StackName = model.StackName,
                ServiceName = model.ServiceName,
                WorkingDir = model.WorkingDir,
                Labels = new Dictionary<string, string>(model.Labels)
            };
        }

        public static ContainerInfo ToModel(ContainerDto dto)
        {
            ContainerState state = Enum.TryParse(dto.State, true, out ContainerState parsed)
                ? parsed
                : ContainerState.Unknown;

            return new ContainerInfo
            {
                Id = dto.Id,
                Name = dto.Name,
                Image = dto.Image,
                ImageDigest = dto.ImageDigest,
                State = state,
                StatusText = dto.StatusText,
                StackName = dto.StackName,
                ServiceName = dto.ServiceName,
                WorkingDir = dto.WorkingDir,
                Labels = new Dictionary<string, string>(dto.Labels)
            };
        }

        public static ContainersMessage ToMessage(GroupedContainers model)
        {
            return new ContainersMessage
            {
                Stacks = model.Stacks.Select(s => new StackDto
                {
                    Name = s.Name,
                    WorkingDir = s.WorkingDir,
                    Containers = s.Containers.Select(ToDto).ToList()
                }).ToList(),
                Standalone = model.Standalone.Select(ToDto).ToList()
            };
        }

        public static GroupedContainers ToModel(ContainersMessage message)
        {
            return new GroupedContainers
            {
                Stacks = message.Stacks.Select(s => new StackInfo
                {
                    Name = s.Name,
                    WorkingDir = s.WorkingDir,
                    Containers = s.Containers.Select(ToModel).ToList()
                }).ToList(),
                Standalone = message.Standalone.Select(ToModel).ToList()
            };
        }

        public static PeerEntryDto ToDto(PeerEntry model)
        {
            return new PeerEntryDto
            {
                NodeId = model.NodeId,
                Host = model.Host,
                Port = model.Port,
                Priority = model.Priority
            };
        }

        public static PeerEntry ToModel(PeerEntryDto dto)
        {
            return new PeerEntry
            {
                NodeId = dto.NodeId,
                Host = dto.Host,
                Port = dto.Port,
                Priority = dto.Priority
            };
        }

        public static PeersMessage ToMessage(IEnumerable<PeerEntry> peers)
        {
            return new PeersMessage { Peers = peers.Select(ToDto).ToList() };
        }

        public static List<PeerEntry> ToModel(PeersMessage message)
        {
            return message.Peers.Select(ToModel).ToList();
        }

        public static UpdateDto ToDto(ImageUpdate model)
        {
            return new UpdateDto
            {
                ContainerId = model.ContainerId,
                ContainerName = model.ContainerName,
                Image = model.Image,
                StackName = model.StackName,
                WorkingDir = model.WorkingDir
            };
        }

        public static ImageUpdate ToModel(UpdateDto dto)
        {
            return new ImageUpdate
            {
                ContainerId = dto.ContainerId,
                ContainerName = dto.ContainerName,
                Image = dto.Image,
                StackName = dto.StackName,
                WorkingDir = dto.WorkingDir
            };
        }

        public static UpdatesMessage ToMessage(IReadOnlyList<ImageUpdate> updates)
        {
            return new UpdatesMessage { Updates = updates.Select(ToDto).ToList() };
        }

        public static List<ImageUpdate> ToModel(UpdatesMessage message)
        {
            return message.Updates.Select(ToModel).ToList();
        }

        public static NotifyMessage ToMessage(ContainerEvent ev)
        {
            return new NotifyMessage
            {
                NodeId = ev.NodeId,
                ContainerName = ev.ContainerName,
                Action = ev.Action,
                Image = ev.Image
            };
        }

        public static ContainerEvent ToModel(NotifyMessage message)
        {
            return new ContainerEvent
            {
                NodeId = message.NodeId,
                ContainerName = message.ContainerName,
                Action = message.Action,
                Image = message.Image
            };
        }
    }
}
