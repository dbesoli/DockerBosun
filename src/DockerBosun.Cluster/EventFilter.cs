using DockerBosun.Core.Configuration;

namespace DockerBosun.Cluster
{
    /// <summary>Pure decision of whether a Docker event should be notified, per the events config.</summary>
    public static class EventFilter
    {
        public static bool ShouldNotify(string action, string containerName, EventsConfig config)
        {
            if (!config.Enabled)
            {
                return false;
            }

            if (!config.Monitored.Contains(action))
            {
                return false;
            }

            if (config.Ignored.Contains(containerName))
            {
                return false;
            }

            return true;
        }
    }
}
