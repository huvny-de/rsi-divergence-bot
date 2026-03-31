using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RSIBot.Config;
using RSIBot.Feed;
using RSIBot.Models;
using RSIBot.Notifications;

namespace RSIBot.Infrastructure;

/// <summary>
/// Main background worker.
///
/// Lifecycle:
///   StartAsync  → send startup notification
///   ExecuteAsync → placeholder loop (replace with real WebSocket feed later)
///   StopAsync   → send shutdown notification
///
/// The actual candle ingestion (Binance WebSocket) will be wired here
/// once the feed layer is added. For now the worker logs that it is running.
/// </summary>
public sealed class DivergenceWorker : BackgroundService
{
    private readonly EngineRouter                   _router;
    private readonly INotifier                      _notifier;
    private readonly BotOptions                     _opts;
    private readonly ILogger<DivergenceWorker>      _logger;
    private readonly IHostApplicationLifetime       _lifetime;
    private readonly BinanceWebSocketClient         _feed;

    public DivergenceWorker(
        EngineRouter                    router,
        INotifier                       notifier,
        IOptions<BotOptions>            opts,
        ILogger<DivergenceWorker>       logger,
        IHostApplicationLifetime        lifetime,
        BinanceWebSocketClient          feed)
    {
        _router   = router;
        _notifier = notifier;
        _opts     = opts.Value;
        _logger   = logger;
        _lifetime = lifetime;
        _feed     = feed;

        // Wire signal output → notifier
        _router.OnSignal += async (tf, signal) =>
        {
            _logger.LogInformation(
                "[{Timeframe}] {SignalType} divergence — Price={Price:F2} RSI={Rsi:F2}",
                tf, signal.SignalType, signal.Price, signal.Rsi);

            await _notifier.SendSignalAsync(signal, tf);
        };

        // Wire candle feed → engine router
        _feed.OnCandleClosed += (symbol, interval, candle) =>
        {
            _router.Feed(symbol, interval, candle);
            return Task.CompletedTask;
        };
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("RSI Bot starting. Symbols={Symbols} Timeframes={TF}",
            string.Join(",", _opts.Symbols), string.Join(",", _opts.Timeframes));

        await _notifier.SendTextAsync(
            $"🚀 RSI Bot started\nSymbols: `{string.Join(", ", _opts.Symbols)}`\nTimeframes: `{string.Join(", ", _opts.Timeframes)}`",
            cancellationToken);

        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DivergenceWorker running. Connecting to Binance...");

        await _feed.RunAsync(_opts.Symbols, _opts.Timeframes, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogWarning("RSI Bot stopping");

        await _notifier.SendTextAsync("⚠️ RSI Bot stopped", cancellationToken);

        await base.StopAsync(cancellationToken);
    }
}
