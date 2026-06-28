using System.Collections.Generic;

namespace DockerBosun.Core.Configuration
{
    /// <summary>Proactive update-check settings.</summary>
    public sealed class UpdateCheckConfig
    {
        public bool Enabled { get; set; } = true;
        public int IntervalHours { get; set; } = 72;
        public List<string> Ignored { get; set; } = new List<string>();
    }
}
