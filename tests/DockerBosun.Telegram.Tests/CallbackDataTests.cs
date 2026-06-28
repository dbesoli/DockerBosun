using DockerBosun.Telegram;
using DockerBosun.Telegram.Models;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public class CallbackDataTests
    {
        [Fact]
        public void EncodeCommand_ReturnsVerbUnchanged()
        {
            Assert.Equal("list", CallbackData.EncodeCommand("list"));
        }

        [Fact]
        public void EncodeAction_JoinsNodeActionIdWithColons()
        {
            Assert.Equal("rpi5:stop:abc123", CallbackData.EncodeAction("rpi5", "stop", "abc123"));
        }

        [Fact]
        public void Decode_ThreeParts_IsActionTarget()
        {
            CallbackTarget target = CallbackData.Decode("rpi5:stop:abc123");
            Assert.False(target.IsCommand);
            Assert.Equal("rpi5", target.NodeId);
            Assert.Equal("stop", target.Action);
            Assert.Equal("abc123", target.ContainerId);
        }

        [Fact]
        public void Decode_BareWord_IsCommandTarget()
        {
            CallbackTarget target = CallbackData.Decode("list");
            Assert.True(target.IsCommand);
            Assert.Equal("list", target.Action);
            Assert.Null(target.NodeId);
            Assert.Null(target.ContainerId);
        }

        [Fact]
        public void Decode_IdWithColon_KeepsRemainderAsContainerId()
        {
            CallbackTarget target = CallbackData.Decode("rpi5:upgrade:my:stack");
            Assert.False(target.IsCommand);
            Assert.Equal("rpi5", target.NodeId);
            Assert.Equal("upgrade", target.Action);
            Assert.Equal("my:stack", target.ContainerId);
        }

        [Fact]
        public void EncodeActionThenDecode_RoundTrips()
        {
            CallbackTarget target = CallbackData.Decode(CallbackData.EncodeAction("macmini", "info", "deadbeef0000"));
            Assert.Equal("macmini", target.NodeId);
            Assert.Equal("info", target.Action);
            Assert.Equal("deadbeef0000", target.ContainerId);
        }
    }
}
