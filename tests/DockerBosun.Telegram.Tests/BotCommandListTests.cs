using System.Collections.Generic;
using DockerBosun.Telegram;
using DockerBosun.Telegram.Models;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public sealed class BotCommandListTests
    {
        [Fact]
        public void Default_ReturnsThirteenCommandsWithoutSlashes()
        {
            IReadOnlyList<BotCommandDescriptor> commands = BotCommandList.Default();

            Assert.Equal(13, commands.Count);
            Assert.Equal("start",      commands[0].Command);
            Assert.Equal("list",       commands[1].Command);
            Assert.Equal("run",        commands[2].Command);
            Assert.Equal("stop",       commands[3].Command);
            Assert.Equal("restart",    commands[4].Command);
            Assert.Equal("info",       commands[5].Command);
            Assert.Equal("update",     commands[6].Command);
            Assert.Equal("upgrade",    commands[7].Command);
            Assert.Equal("upgradeall", commands[8].Command);
            Assert.Equal("cluster",    commands[9].Command);
            Assert.Equal("nodes",      commands[10].Command);
            Assert.Equal("addnode",    commands[11].Command);
            Assert.Equal("removenode", commands[12].Command);

            foreach (BotCommandDescriptor d in commands)
            {
                Assert.False(d.Command.StartsWith("/"),
                    "Command '" + d.Command + "' must not start with '/'");
            }
        }

        [Fact]
        public void Default_IncludesDescriptionsForCommandsAndKeyCommands()
        {
            IReadOnlyList<BotCommandDescriptor> commands = BotCommandList.Default();

            BotCommandDescriptor clusterCmd = Assert.Single(commands, c => c.Command == "cluster");
            Assert.Equal("Show cluster status", clusterCmd.Description);

            BotCommandDescriptor addnodeCmd = Assert.Single(commands, c => c.Command == "addnode");
            Assert.Equal("Add a peer (host:port)", addnodeCmd.Description);
        }
    }
}
