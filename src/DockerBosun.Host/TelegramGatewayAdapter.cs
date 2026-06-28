using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Telegram;
using DockerBosun.Telegram.Models;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace DockerBosun.Host
{
    /// <summary>Adapts the transport-neutral <see cref="ITelegramGateway"/> onto Telegram.Bot.</summary>
    public sealed class TelegramGatewayAdapter : ITelegramGateway
    {
        private readonly ITelegramBotClient _bot;

        public TelegramGatewayAdapter(ITelegramBotClient bot)
        {
            _bot = bot;
        }

        public async Task SendTextAsync(long chatId, string text, BotKeyboard? keyboard, CancellationToken ct)
        {
            InlineKeyboardMarkup? markup = keyboard is null ? null : ToMarkup(keyboard);
            await _bot.SendMessage(chatId, text, replyMarkup: markup, cancellationToken: ct);
        }

        public async Task AnswerCallbackAsync(string callbackId, string? text, CancellationToken ct)
        {
            await _bot.AnswerCallbackQuery(callbackId, text, cancellationToken: ct);
        }

        public async Task SetCommandsAsync(IReadOnlyList<BotCommandDescriptor> commands, CancellationToken ct)
        {
            List<BotCommand> botCommands = new List<BotCommand>();
            foreach (BotCommandDescriptor d in commands)
            {
                botCommands.Add(new BotCommand { Command = d.Command, Description = d.Description });
            }

            await _bot.SetMyCommands(botCommands, cancellationToken: ct);
        }

        private static InlineKeyboardMarkup ToMarkup(BotKeyboard keyboard)
        {
            List<List<InlineKeyboardButton>> rows = new List<List<InlineKeyboardButton>>();
            foreach (IReadOnlyList<BotButton> row in keyboard.Rows)
            {
                List<InlineKeyboardButton> buttons = new List<InlineKeyboardButton>();
                foreach (BotButton button in row)
                {
                    buttons.Add(InlineKeyboardButton.WithCallbackData(button.Text, button.CallbackData));
                }

                rows.Add(buttons);
            }

            return new InlineKeyboardMarkup(rows);
        }
    }
}
