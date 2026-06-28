using System;
using DockerBosun.Core.Models;

namespace DockerBosun.Docker
{
    /// <summary>Maps the Docker Engine state string to a <see cref="ContainerState"/>.</summary>
    public static class ContainerStateMapper
    {
        public static ContainerState FromDockerState(string? state)
        {
            if (string.IsNullOrWhiteSpace(state))
            {
                return ContainerState.Unknown;
            }

            return state.Trim().ToLowerInvariant() switch
            {
                "running" => ContainerState.Running,
                "exited" => ContainerState.Exited,
                "created" => ContainerState.Created,
                "restarting" => ContainerState.Restarting,
                "paused" => ContainerState.Paused,
                "dead" => ContainerState.Dead,
                _ => ContainerState.Unknown
            };
        }
    }
}
