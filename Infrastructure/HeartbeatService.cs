using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RSIBot.Config;

namespace RSIBot.Infrastructure;

/// <summary>
/// Dead-Man's-Switch heartbeat service.
///
/// Periodically pings a configured URL (e.g. healthchecks.io or BetterStack).
/// If the bot crashes or hangs, pings stop → the monitoring service alerts YOU.
///
/// This is superior to a self-report "I'm alive" Telegram message because:
///   - If the app crashes, Telegram messages stop with it.
///   - External monitors notice the silence and alert you immediately.
///
/// ── Setup (free tier) ────────────────────────────────────────────────────────
///   Option A — healthchecks.io
///     1. Create account → New Check → copy the ping URL
///     2. Set Heartbeat:PingUrl in appsettings.json
///     3. Configure alert (email/Telegram/Slack) on the healthchecks.io site
///
///   Option B — BetterStack Uptime (betterstack.com)
///     1. Create Heartbeat monitor → copy the ping URL
///     2. Same setup as above
/// </summary>
public sealed class HeartbeatService : BackgroundService
{
    private readonly HeartbeatOptions          _opts;
    private readonly HttpClient                _http;
    private readonly ILogger<HeartbeatService> _logger;

    public HeartbeatService(
        IOptions<HeartbeatOptions>      opts,
        HttpClient                      http,
        ILogger<HeartbeatService>       logger)
    {
        _opts   = opts.Value;
        _http   = http;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_opts.PingUrl))
        {
            _logger.LogWarning(
                "Heartbeat is disabled — set Heartbeat:PingUrl in appsettings.json " +
                "to enable dead-man's-switch monitoring (recommended: healthchecks.io).");
            return;
        }

        var interval = TimeSpan.FromHours(_opts.IntervalHours);
        _logger.LogInformation(
            "Heartbeat started. Pinging every {Hours}h → {Url}",
            _opts.IntervalHours, _opts.PingUrl);

        // Ping immediately on startup so the monitoring service registers the bot is alive
        await PingAsync(stoppingToken);

        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PingAsync(stoppingToken);
        }
    }

    private async Task PingAsync(CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync(_opts.PingUrl, ct);
            _logger.LogDebug("Heartbeat ping OK ({Status})", (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Log but never crash — a failed ping is not fatal for the bot itself
            _logger.LogWarning(ex, "Heartbeat ping failed");
        }
    }
}
