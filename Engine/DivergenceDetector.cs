using RSIBot.Config;
using RSIBot.Models;

namespace RSIBot.Engine;

/// <summary>
/// Compares two sequential pivots of the same type and decides whether
/// a bullish or bearish RSI divergence exists, applying the RSI extreme filter.
/// </summary>
public sealed class DivergenceDetector
{
    private readonly TimeframeSettings _settings;

    // Last confirmed pivot per type
    private Pivot? _lastLow;
    private Pivot? _lastHigh;

    public DivergenceDetector(TimeframeSettings settings)
    {
        _settings = settings;
    }

    /// <summary>
    /// Feed a newly confirmed pivot.
    /// Returns an unconfirmed divergence signal if the RSI divergence condition is met,
    /// otherwise null. Candle confirmation is handled by <see cref="DivergenceEngine"/>.
    /// </summary>
    public DivergenceSignal? Evaluate(Pivot newPivot, DateTime signalTime)
    {
        if (newPivot.PivotType == PivotType.Low)
        {
            var signal = TryBullish(_lastLow, newPivot, signalTime);
            _lastLow   = newPivot;
            return signal;
        }
        else
        {
            var signal = TryBearish(_lastHigh, newPivot, signalTime);
            _lastHigh  = newPivot;
            return signal;
        }
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private DivergenceSignal? TryBullish(Pivot? prev, Pivot curr, DateTime time)
    {
        if (prev is null) return null;

        // Price makes lower low, RSI makes higher low
        bool priceLower = curr.Price < prev.Price;
        bool rsiHigher  = curr.Rsi   > prev.Rsi;

        if (!priceLower || !rsiHigher) return null;

        // RSI extreme filter: current pivot RSI must be in oversold zone
        if (curr.Rsi > _settings.PivotRsiExtremeLow) return null;

        return new DivergenceSignal
        {
            SignalType = SignalType.Bullish,
            Pivot1     = prev,
            Pivot2     = curr,
            Time       = time,
            Price      = curr.Price,
            Rsi        = curr.Rsi
        };
    }

    private DivergenceSignal? TryBearish(Pivot? prev, Pivot curr, DateTime time)
    {
        if (prev is null) return null;

        // Price makes higher high, RSI makes lower high
        bool priceHigher = curr.Price > prev.Price;
        bool rsiLower    = curr.Rsi   < prev.Rsi;

        if (!priceHigher || !rsiLower) return null;

        // RSI extreme filter: current pivot RSI must be in overbought zone
        if (curr.Rsi < _settings.PivotRsiExtremeHigh) return null;

        return new DivergenceSignal
        {
            SignalType = SignalType.Bearish,
            Pivot1     = prev,
            Pivot2     = curr,
            Time       = time,
            Price      = curr.Price,
            Rsi        = curr.Rsi
        };
    }
}
