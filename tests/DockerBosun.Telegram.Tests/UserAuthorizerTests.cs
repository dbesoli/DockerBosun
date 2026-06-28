using DockerBosun.Telegram;
using Xunit;

namespace DockerBosun.Telegram.Tests
{
    public class UserAuthorizerTests
    {
        [Fact]
        public void IsAuthorized_MatchingId_ReturnsTrue()
        {
            UserAuthorizer authorizer = new UserAuthorizer(42L);
            Assert.True(authorizer.IsAuthorized(42L));
        }

        [Fact]
        public void IsAuthorized_DifferentId_ReturnsFalse()
        {
            UserAuthorizer authorizer = new UserAuthorizer(42L);
            Assert.False(authorizer.IsAuthorized(99L));
        }
    }
}
