using System;
using System.Collections.Generic;

namespace DockerBosun.Cluster
{
    /// <summary>Coalesces repeated events: allows a key at most once per window. Time is passed in;
    /// thread-safe for concurrent event callbacks.</summary>
    public sealed class EventDebouncer
    {
        private readonly object _gate = new object();
        private readonly Dictionary<string, DateTimeOffset> _lastAllowed = new Dictionary<string, DateTimeOffset>();

        public bool Allow(string key, DateTimeOffset now, TimeSpan window)
        {
            lock (_gate)
            {
                if (_lastAllowed.TryGetValue(key, out DateTimeOffset last) && (now - last) <= window)
                {
                    return false;
                }

                _lastAllowed[key] = now;
                return true;
            }
        }
    }
}
