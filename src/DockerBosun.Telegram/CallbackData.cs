using DockerBosun.Telegram.Models;

namespace DockerBosun.Telegram
{
    /// <summary>Encodes/decodes inline-button payloads: a bare verb (command) or "node:action:id".</summary>
    public static class CallbackData
    {
        public static string EncodeCommand(string verb)
        {
            return verb;
        }

        public static string EncodeAction(string nodeId, string action, string containerId)
        {
            return nodeId + ":" + action + ":" + containerId;
        }

        public static CallbackTarget Decode(string data)
        {
            string[] parts = data.Split(':', 3);
            if (parts.Length == 3)
            {
                return new CallbackTarget
                {
                    NodeId = parts[0],
                    Action = parts[1],
                    ContainerId = parts[2]
                };
            }

            return new CallbackTarget { Action = data };
        }
    }
}
