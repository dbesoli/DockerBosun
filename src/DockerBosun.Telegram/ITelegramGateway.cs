using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Telegram.Models;

namespace DockerBosun.Telegram
{
    /// <summary>Narrow outbound interface to Telegram, transport-neutral for testability.</summary>
    public interface ITelegramGateway
    {
        Task SendTextAsync(long chatId, string text, BotKeyboard? keyboard, CancellationToken ct);

        Task AnswerCallbackAsync(string callbackId, string? text, CancellationToken ct);

        Task SetCommandsAsync(IReadOnlyList<BotCommandDescriptor> commands, CancellationToken ct);
    }
}
