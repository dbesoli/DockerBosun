using System.Collections.Generic;

namespace DockerBosun.Core.Configuration
{
    /// <summary>Docker-event notification settings.</summary>
    public sealed class EventsConfig
    {
        public bool Enabled { get; set; } = true;
        public List<string> Monitored { get; set; } = new List<string> { "start", "stop", "die", "create" };
        public List<string> Ignored { get; set; } = new List<string>();
    }
}
