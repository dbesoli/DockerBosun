namespace DockerBosun.Telegram
{
    /// <summary>Helpers for working with Docker container ids in the UI layer.</summary>
    public static class ContainerIds
    {
        private const int ShortLength = 12;

        public static string Short(string id)
        {
            if (id.Length <= ShortLength)
            {
                return id;
            }

            return id.Substring(0, ShortLength);
        }
    }
}
