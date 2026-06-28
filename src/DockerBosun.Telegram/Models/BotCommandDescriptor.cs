namespace DockerBosun.Telegram.Models
{
    /// <summary>Describes a single Telegram bot command (command name + help text).</summary>
    public sealed record BotCommandDescriptor
    {
        public required string Command { get; init; }
        public required string Description { get; init; }
    }
}
