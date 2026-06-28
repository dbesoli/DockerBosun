using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Telegram;
using DockerBosun.Telegram.Models;

namespace DockerBosun.Telegram.Tests.Fakes
{
    public sealed record SentMessage(long ChatId, string Text, BotKeyboard? Keyboard);

    public sealed record AnsweredCallback(string CallbackId, string? Text);

    public sealed class FakeTelegramGateway : ITelegramGateway
    {
        public List<SentMessage> Sent { get; } = new List<SentMessage>();
        public List<AnsweredCallback> Answered { get; } = new List<AnsweredCallback>();
        public List<IReadOnlyList<BotCommandDescriptor>> CommandSets { get; } = new List<IReadOnlyList<BotCommandDescriptor>>();

        public Task SendTextAsync(long chatId, string text, BotKeyboard? keyboard, CancellationToken ct)
        {
            Sent.Add(new SentMessage(chatId, text, keyboard));
            return Task.CompletedTask;
        }

        public Task AnswerCallbackAsync(string callbackId, string? text, CancellationToken ct)
        {
            Answered.Add(new AnsweredCallback(callbackId, text));
            return Task.CompletedTask;
        }

        public Task SetCommandsAsync(IReadOnlyList<BotCommandDescriptor> commands, CancellationToken ct)
        {
            CommandSets.Add(commands);
            return Task.CompletedTask;
        }
    }
}
