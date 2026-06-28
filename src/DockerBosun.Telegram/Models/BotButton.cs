namespace DockerBosun.Telegram.Models
{
    /// <summary>One inline keyboard button: a label and its callback payload.</summary>
    public sealed record BotButton
    {
        public required string Text { get; init; }
        public required string CallbackData { get; init; }
    }
}
