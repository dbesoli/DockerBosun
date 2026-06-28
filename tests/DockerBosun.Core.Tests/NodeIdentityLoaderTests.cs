using System;
using System.Collections.Generic;
using DockerBosun.Core.Configuration;
using Xunit;

namespace DockerBosun.Core.Tests
{
    public class NodeIdentityLoaderTests
    {
        private static Dictionary<string, string?> ValidEnv()
        {
            return new Dictionary<string, string?>
            {
                ["BOSUN_NODE_ID"] = "rpi5",
                ["BOSUN_PRIORITY"] = "100",
                ["BOSUN_SHARED_TOKEN"] = "tok",
                ["BOSUN_TELEGRAM_BOT_TOKEN"] = "bot",
                ["BOSUN_TELEGRAM_ALLOWED_USER_ID"] = "42",
                ["BOSUN_DOCKER_BASE_PATH"] = "/home/user/docker",
                ["BOSUN_RPC_PORT"] = "9100"
            };
        }

        [Fact]
        public void Load_ValidEnv_ReturnsIdentity()
        {
            NodeIdentity id = NodeIdentityLoader.Load(ValidEnv());

            Assert.Equal("rpi5", id.NodeId);
            Assert.Equal(100, id.Priority);
            Assert.Equal("tok", id.SharedToken);
            Assert.Equal("bot", id.TelegramBotToken);
            Assert.Equal(42L, id.AllowedUserId);
            Assert.Equal("/home/user/docker", id.DockerBasePath);
            Assert.Equal(9100, id.RpcPort);
        }

        [Fact]
        public void Load_MissingRpcPort_DefaultsTo9100()
        {
            Dictionary<string, string?> env = ValidEnv();
            env.Remove("BOSUN_RPC_PORT");

            NodeIdentity id = NodeIdentityLoader.Load(env);

            Assert.Equal(9100, id.RpcPort);
        }

        [Fact]
        public void Load_MissingRequiredKey_ThrowsWithKeyName()
        {
            Dictionary<string, string?> env = ValidEnv();
            env["BOSUN_SHARED_TOKEN"] = "";

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
                () => NodeIdentityLoader.Load(env));
            Assert.Contains("BOSUN_SHARED_TOKEN", ex.Message);
        }

        [Fact]
        public void Load_MalformedPriority_ThrowsWithKeyName()
        {
            Dictionary<string, string?> env = ValidEnv();
            env["BOSUN_PRIORITY"] = "abc";

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
                () => NodeIdentityLoader.Load(env));
            Assert.Contains("BOSUN_PRIORITY", ex.Message);
        }

        [Fact]
        public void Load_MalformedRpcPort_ThrowsWithKeyName()
        {
            Dictionary<string, string?> env = ValidEnv();
            env["BOSUN_RPC_PORT"] = "not-a-number";

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
                () => NodeIdentityLoader.Load(env));
            Assert.Contains("BOSUN_RPC_PORT", ex.Message);
        }
    }
}
