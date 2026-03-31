using Microsoft.Extensions.Options;
using RSIBot.Config;
using RSIBot.Engine;
using RSIBot.Models;

namespace RSIBot.Infrastructure;

/// <summary>
/// Routes closed candles to the correct <see cref="DivergenceEngine"/> by symbol + timeframe.
///
/// Each (symbol, timeframe) pair gets its own isolated engine instance — they share no state.
/// </summary>
public sealed class EngineRouter
{
    private static readonly Dictionary<string, TimeframeSettings> SettingsMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["15m"] = TimeframeSettings.M15,
            ["1h"]  = TimeframeSettings.H1,
            ["4h"]  = TimeframeSettings.H4,
            ["1d"]  = TimeframeSettings.Daily,
        };

    private readonly Dictionary<string, DivergenceEngine> _engines;

    public event Action<string, DivergenceSignal>? OnSignal;

    public EngineRouter(IOptions<BotOptions> opts)
    {
        _engines = new Dictionary<string, DivergenceEngine>(StringComparer.OrdinalIgnoreCase);

        foreach (var symbol in opts.Value.Symbols)
        {
            foreach (var tf in opts.Value.Timeframes)
            {
                if (!SettingsMap.TryGetValue(tf, out var settings))
                    continue;

                var key    = $"{symbol.ToUpperInvariant()}:{tf}";
                var label  = $"{symbol.ToUpperInvariant()} {tf}";
                var engine = new DivergenceEngine(settings);
                engine.OnSignal += signal => OnSignal?.Invoke(label, signal);
                _engines[key] = engine;
            }
        }
    }

    /// <summary>Feed a closed candle from a specific symbol + timeframe.</summary>
    public void Feed(string symbol, string interval, Candle candle)
    {
        var key = $"{symbol.ToUpperInvariant()}:{interval}";
        if (_engines.TryGetValue(key, out var engine))
            engine.OnCandleClose(candle);
    }
}
