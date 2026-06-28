using System.Collections.Generic;
using DockerBosun.Telegram.Models;

namespace DockerBosun.Telegram
{
    /// <summary>Canonical list of bot commands registered in the Telegram command menu.</summary>
    public static class BotCommandList
    {
        public static IReadOnlyList<BotCommandDescriptor> Default()
        {
            return new List<BotCommandDescriptor>
            {
                new BotCommandDescriptor { Command = "start",      Description = "Show the menu" },
                new BotCommandDescriptor { Command = "list",       Description = "List containers across the fleet" },
                new BotCommandDescriptor { Command = "run",        Description = "Start a stopped container" },
                new BotCommandDescriptor { Command = "stop",       Description = "Stop a running container" },
                new BotCommandDescriptor { Command = "restart",    Description = "Restart a container" },
                new BotCommandDescriptor { Command = "info",       Description = "Container details" },
                new BotCommandDescriptor { Command = "update",     Description = "Check for image updates" },
                new BotCommandDescriptor { Command = "upgrade",    Description = "Upgrade a stack" },
                new BotCommandDescriptor { Command = "upgradeall", Description = "Upgrade everything with an update" },
                new BotCommandDescriptor { Command = "cluster",    Description = "Show cluster status" },
                new BotCommandDescriptor { Command = "nodes",      Description = "List nodes and roles" },
                new BotCommandDescriptor { Command = "addnode",    Description = "Add a peer (host:port)" },
                new BotCommandDescriptor { Command = "removenode", Description = "Remove a peer" },
            };
        }
    }
}
