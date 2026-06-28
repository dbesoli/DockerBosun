using DockerBosun.Telegram;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public class ContainerIdsTests
    {
        [Fact]
        public void Short_LongId_ReturnsFirst12Chars()
        {
            string result = ContainerIds.Short("0123456789abcdef0123456789abcdef");
            Assert.Equal("0123456789ab", result);
        }

        [Fact]
        public void Short_ShortId_ReturnsWholeString()
        {
            string result = ContainerIds.Short("abc");
            Assert.Equal("abc", result);
        }
    }
}
