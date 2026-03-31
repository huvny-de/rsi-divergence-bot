using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RSIBot.Models;

namespace RSIBot.Feed;

/// <summary>
/// Connects to Binance WebSocket combined stream and emits closed candles.
///
/// URL format (USDT-M Perpetual Futures):
///   wss://fstream.binance.com/stream?streams=btcusdt@kline_15m/ethusdt@kline_1h/...
///
/// Reconnect strategy: exponential backoff capped at 60 seconds.
/// </summary>
public sealed class BinanceWebSocketClient : IAsyncDisposable
{
    private readonly ILogger<BinanceWebSocketClient> _logger;
    private ClientWebSocket? _ws;

    /// <summary>Fired when a candle is CLOSED. Provides (symbol, interval, candle).</summary>
    public event Func<string, string, Candle, Task>? OnCandleClosed;

    public BinanceWebSocketClient(ILogger<BinanceWebSocketClient> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Subscribes to kline streams for all given symbols and intervals (USDT-M perpetual futures)
    /// and processes messages until <paramref name="ct"/> is cancelled.
    /// </summary>
    public async Task RunAsync(IEnumerable<string> symbols, IEnumerable<string> intervals, CancellationToken ct)
    {
        var symbolList   = symbols.ToArray();
        var intervalList = intervals.ToArray();

        var streams = symbolList
            .SelectMany(s => intervalList.Select(i => $"{s.ToLowerInvariant()}@kline_{i}"))
            .ToArray();

        var url = $"wss://fstream.binance.com/stream?streams={string.Join("/", streams)}";

        int retryCount = 0;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                _ws?.Dispose();
                _ws = new ClientWebSocket();

                _logger.LogInformation("Connecting to Binance WebSocket — streams: {Streams}", string.Join(", ", streams));

                await _ws.ConnectAsync(new Uri(url), ct);
                retryCount = 0;

                _logger.LogInformation("Binance WebSocket connected ✓");

                await ReceiveLoopAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                retryCount++;
                int delaySec = Math.Min((int)Math.Pow(2, retryCount), 60);

                _logger.LogWarning(ex,
                    "WebSocket disconnected (attempt {Retry}). Reconnecting in {Delay}s...",
                    retryCount, delaySec);

                await Task.Delay(TimeSpan.FromSeconds(delaySec), ct);
            }
        }
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        var buffer = new byte[8192];

        while (_ws!.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;

            // Handle fragmented frames
            do
            {
                result = await _ws.ReceiveAsync(buffer, ct);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogWarning("Binance WebSocket closed by server");
                    return;
                }

                ms.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            var json = Encoding.UTF8.GetString(ms.ToArray());
            ProcessMessage(json);
        }
    }

    private void ProcessMessage(string json)
    {
        try
        {
            using var doc  = JsonDocument.Parse(json);
            var root       = doc.RootElement;

            // Combined stream wraps payload in { "stream": "...", "data": {...} }
            if (!root.TryGetProperty("data", out var data))
                return;

            if (!data.TryGetProperty("e", out var eventType) || eventType.GetString() != "kline")
                return;

            var k = data.GetProperty("k");

            // Only process CLOSED candles
            bool isClosed = k.GetProperty("x").GetBoolean();
            if (!isClosed) return;

            string symbol   = k.GetProperty("s").GetString()!;
            string interval = k.GetProperty("i").GetString()!;

            var candle = new Candle
            {
                Time  = DateTimeOffset.FromUnixTimeMilliseconds(k.GetProperty("t").GetInt64()).UtcDateTime,
                Open  = decimal.Parse(k.GetProperty("o").GetString()!),
                High  = decimal.Parse(k.GetProperty("h").GetString()!),
                Low   = decimal.Parse(k.GetProperty("l").GetString()!),
                Close = decimal.Parse(k.GetProperty("c").GetString()!)
            };

            _logger.LogDebug(
                "[{Symbol} {Interval}] Candle closed — O={O} H={H} L={L} C={C}",
                symbol, interval, candle.Open, candle.High, candle.Low, candle.Close);

            OnCandleClosed?.Invoke(symbol, interval, candle);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse Binance message: {Json}", json[..Math.Min(200, json.Length)]);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_ws is not null)
        {
            if (_ws.State == WebSocketState.Open)
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Shutdown", CancellationToken.None);

            _ws.Dispose();
        }
    }
}
