using System.Collections.Generic;

namespace DockerBosun.Telegram.Models
{
    /// <summary>A transport-neutral inline keyboard: rows of buttons.</summary>
    public sealed record BotKeyboard
    {
        public required IReadOnlyList<IReadOnlyList<BotButton>> Rows { get; init; }
    }
}
