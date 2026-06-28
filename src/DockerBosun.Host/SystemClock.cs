using System;
using DockerBosun.Cluster;

namespace DockerBosun.Host
{
    /// <summary>Real wall-clock implementation of <see cref="IClock"/>.</summary>
    public sealed class SystemClock : IClock
    {
        public DateTimeOffset UtcNow
        {
            get { return DateTimeOffset.UtcNow; }
        }
    }
}
