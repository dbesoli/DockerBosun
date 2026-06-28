using System;
using System.Threading;
using System.Threading.Tasks;
using DockerBosun.Cluster;
using DockerBosun.Telegram;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace DockerBosun.Host
{
    /// <summary>Real Telegram receiver: long-polls under a private cancellation token that Stop() cancels.</summary>
    public sealed class TelegramReceiver : ITelegramReceiver
    {
        private readonly ITelegramBotClient _bot;
        private readonly BotCommandRouter _router;
        private readonly ILogger<TelegramReceiver> _logger;
        private CancellationTokenSource? _cts;

        public TelegramReceiver(ITelegramBotClient bot, BotCommandRouter router, ILogger<TelegramReceiver> logger)
        {
            _bot = bot;
            _router = router;
            _logger = logger;
        }

        public bool IsRunning
        {
            get { return _cts is not null; }
        }

        // Start/Stop are invoked only from the single-threaded LeaderReceiverController reconcile loop;
        // _cts is not synchronized for concurrent callers.
        public void Start()
        {
            if (_cts is not null)
            {
                return;
            }

            _cts = new CancellationTokenSource();
            ReceiverOptions options = new ReceiverOptions
            {
                AllowedUpdates = new UpdateType[] { UpdateType.Message, UpdateType.CallbackQuery }
            };
            _bot.StartReceiving(HandleUpdateAsync, HandleErrorAsync, options, _cts.Token);
            _logger.LogInformation("Telegram receiver started.");
        }

        public void Stop()
        {
            if (_cts is null)
            {
                return;
            }

            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
            _logger.LogInformation("Telegram receiver stopped.");
        }

        private async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
        {
            try
            {
                if (update.Message is { } message && message.Text is { } messageText)
                {
                    long userId = message.From?.Id ?? 0L;
                    string command = messageText.Split(' ')[0];
                    await _router.HandleCommandAsync(userId, message.Chat.Id, command, ct);
                }
                else if (update.CallbackQuery is { } callback && callback.Data is { } callbackData)
                {
                    long userId = callback.From.Id;
                    long chatId = callback.Message?.Chat.Id ?? userId;
                    await _router.HandleCallbackAsync(userId, callback.Id, chatId, callbackData, ct);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle update.");
            }
        }

        private Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, CancellationToken ct)
        {
            // When two nodes poll the same bot simultaneously, Telegram returns 409.
            // The losing node must release its long-poll; the LeaderReceiverController will
            // restart it on the next reconcile only if this node is still leader.
            if (exception is ApiRequestException api && api.ErrorCode == 409)
            {
                _logger.LogWarning("Another node is polling Telegram (409); releasing the receiver.");
                Stop();
                return Task.CompletedTask;
            }

            _logger.LogError(exception, "Telegram polling error.");
            return Task.CompletedTask;
        }
    }
}
