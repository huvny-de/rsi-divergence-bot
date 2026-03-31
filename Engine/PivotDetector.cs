using RSIBot.Models;

namespace RSIBot.Engine;

/// <summary>
/// Detects pivot highs and pivot lows from a rolling window of three candles.
///
/// Pivot Low  : low[i-1]  &lt;  low[i-2]  AND  low[i-1]  &lt;  low[i]
/// Pivot High : high[i-1] &gt;  high[i-2] AND  high[i-1] &gt;  high[i]
///
/// A pivot is confirmed one candle after it forms (candle i confirms candle i-1).
/// </summary>
public sealed class PivotDetector
{
    // Sliding window: [0] oldest … [2] newest
    private readonly (Candle Candle, decimal Rsi, int Index)?[] _window = new (Candle, decimal, int)?[3];
    private int _globalIndex = -1;

    /// <summary>
    /// Feed the latest closed candle together with its computed RSI.
    /// Returns the confirmed pivot (one candle ago) if one is detected, otherwise null.
    /// </summary>
    public Pivot? Feed(Candle candle, decimal rsi)
    {
        _globalIndex++;

        // Shift window
        _window[0] = _window[1];
        _window[1] = _window[2];
        _window[2] = (candle, rsi, _globalIndex);

        if (_window[0] is null || _window[1] is null || _window[2] is null)
            return null;

        var prev  = _window[0]!.Value;
        var mid   = _window[1]!.Value;
        var next  = _window[2]!.Value;

        // Pivot Low: mid.Low < prev.Low  AND  mid.Low < next.Low
        if (mid.Candle.Low < prev.Candle.Low && mid.Candle.Low < next.Candle.Low)
        {
            return new Pivot
            {
                Index     = mid.Index,
                Price     = mid.Candle.Low,
                Rsi       = mid.Rsi,
                PivotType = PivotType.Low
            };
        }

        // Pivot High: mid.High > prev.High  AND  mid.High > next.High
        if (mid.Candle.High > prev.Candle.High && mid.Candle.High > next.Candle.High)
        {
            return new Pivot
            {
                Index     = mid.Index,
                Price     = mid.Candle.High,
                Rsi       = mid.Rsi,
                PivotType = PivotType.High
            };
        }

        return null;
    }
}
