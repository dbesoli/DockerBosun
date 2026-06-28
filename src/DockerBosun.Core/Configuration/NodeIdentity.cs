namespace DockerBosun.Core.Configuration
{
    /// <summary>Per-node secrets and identity, sourced from the .env layer.</summary>
    public sealed record NodeIdentity
    {
        public required string NodeId { get; init; }
        public required int Priority { get; init; }
        public required string SharedToken { get; init; }
        public required string TelegramBotToken { get; init; }
        public required long AllowedUserId { get; init; }
        public required string DockerBasePath { get; init; }
        public required int RpcPort { get; init; }
    }
}
