namespace DockerBosun.Telegram
{
    /// <summary>Authorizes a single Telegram user id.</summary>
    public sealed class UserAuthorizer
    {
        private readonly long _allowedUserId;

        public UserAuthorizer(long allowedUserId)
        {
            _allowedUserId = allowedUserId;
        }

        public bool IsAuthorized(long userId)
        {
            return userId == _allowedUserId;
        }
    }
}
