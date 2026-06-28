using System;

namespace DockerBosun.Cluster
{
    /// <summary>Abstracts the current time so time-dependent logic is testable.</summary>
    public interface IClock
    {
        DateTimeOffset UtcNow { get; }
    }
}
