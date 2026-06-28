using System.Collections.Generic;
using DockerBosun.Core.Models;

namespace DockerBosun.Cluster
{
    /// <summary>Pure diff of fleet updates against what was already announced, so the user is only
    /// notified about NEW updates (not the same pending update every cycle).</summary>
    public static class UpdateAnnouncer
    {
        public sealed record NodeUpdate(string NodeId, ImageUpdate Update);

        public sealed record AnnouncementDiff(IReadOnlyList<NodeUpdate> New, IReadOnlyCollection<string> CurrentKeys);

        public static string Key(string nodeId, ImageUpdate update)
        {
            return nodeId + "|" + update.ContainerName + "|" + update.Image;
        }

        public static AnnouncementDiff Diff(IReadOnlyList<NodeUpdates> current, IReadOnlyCollection<string> previousKeys)
        {
            HashSet<string> previous = new HashSet<string>(previousKeys);
            HashSet<string> currentKeys = new HashSet<string>();
            List<NodeUpdate> fresh = new List<NodeUpdate>();

            foreach (NodeUpdates node in current)
            {
                foreach (ImageUpdate update in node.Updates)
                {
                    string key = Key(node.NodeId, update);
                    currentKeys.Add(key);
                    if (!previous.Contains(key))
                    {
                        fresh.Add(new NodeUpdate(node.NodeId, update));
                    }
                }
            }

            return new AnnouncementDiff(fresh, currentKeys);
        }
    }
}
