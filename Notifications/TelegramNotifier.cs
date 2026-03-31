using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RSIBot.Config;
using RSIBot.Models;

namespace RSIBot.Notifications;

/// <summary>
/// Sends messages to a Telegram chat via the Bot API.
///
/// Setup:
///   1. Create a bot via @BotFather → get BotToken
///   2. Add the bot to a group or get your personal ChatId via @userinfobot
///   3. Set values in appsettings.json (or User Secrets for local dev)
/// </summary>
public sealed class TelegramNotifier : INotifier
{
    private readonly HttpClient           _http;
    private readonly TelegramOptions      _opts;
    private readonly ILogger<TelegramNotifier> _logger;

    public TelegramNotifier(
        HttpClient                    http,
        IOptions<TelegramOptions>     opts,
        ILogger<TelegramNotifier>     logger)
    {
        _http   = http;
        _opts   = opts.Value;
        _logger = logger;
    }

    public async Task SendSignalAsync(DivergenceSignal signal, string label, CancellationToken ct = default)
    {
        string emoji = signal.SignalType == SignalType.Bullish ? "🟢" : "🔴";

        var sb = new StringBuilder();
        sb.AppendLine($"{emoji} *{signal.SignalType.ToString().ToUpperInvariant()} DIVERGENCE*  —  `{label}`");
        sb.AppendLine();
        sb.AppendLine($"🕐 `{signal.Time:yyyy-MM-dd HH:mm} UTC`");
        sb.AppendLine($"💰 Price : `{signal.Price:F2}`");
        sb.AppendLine($"📊 RSI   : `{signal.Rsi:F2}`");
        sb.AppendLine();
        sb.AppendLine($"Pivot 1 → Price: `{signal.Pivot1.Price:F2}`  RSI: `{signal.Pivot1.Rsi:F2}`");
        sb.AppendLine($"Pivot 2 → Price: `{signal.Pivot2.Price:F2}`  RSI: `{signal.Pivot2.Rsi:F2}`");

        await SendTextAsync(sb.ToString(), ct);
    }

    public async Task SendTextAsync(string message, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_opts.BotToken) || string.IsNullOrWhiteSpace(_opts.ChatId))
        {
            _logger.LogWarning("Telegram is not configured. Set BotToken and ChatId in appsettings.");
            return;
        }

        var url     = $"https://api.telegram.org/bot{_opts.BotToken}/sendMessage";
        var payload = new { chat_id = _opts.ChatId, text = message, parse_mode = "Markdown" };

        try
        {
            var response = await _http.PostAsJsonAsync(url, payload, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Telegram message");
        }
    }
}
