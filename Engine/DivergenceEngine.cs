using RSIBot.Config;
using RSIBot.Models;

namespace RSIBot.Engine;

/// <summary>
/// Main orchestration engine.
///
/// Call <see cref="OnCandleClose"/> once per closed candle.
/// Subscribe to <see cref="OnSignal"/> to receive confirmed divergence signals.
///
/// Processing order per candle:
///   1. Update RSI
///   2. Detect pivot (confirmed one candle after formation)
///   3. Check pending confirmation from the previous candle
///   4. Evaluate divergence on any new pivot
///   5. Apply candle confirmation logic
///   6. Emit confirmed signal via <see cref="OnSignal"/>
/// </summary>
public sealed class DivergenceEngine
{
    private readonly RSICalculator      _rsi;
    private readonly PivotDetector      _pivots;
    private readonly DivergenceDetector _divergence;

    // A divergence that is waiting for candle confirmation
    private PendingSignal? _pending;

    public event Action<DivergenceSignal>? OnSignal;

    public DivergenceEngine(TimeframeSettings settings)
    {
        _rsi        = new RSICalculator(settings.RsiPeriod);
        _pivots     = new PivotDetector();
        _divergence = new DivergenceDetector(settings);
    }

    /// <summary>
    /// Feed a closed candle into the engine.
    /// </summary>
    public void OnCandleClose(Candle candle)
    {
        // ── Step 1: Update RSI ────────────────────────────────────────────────
        _rsi.AddClose(candle.Close);

        if (!_rsi.IsReady) return;

        decimal currentRsi = _rsi.Value;

        // ── Step 2: Detect pivot (this candle confirms pivot at [i-1]) ────────
        Pivot? newPivot = _pivots.Feed(candle, currentRsi);

        // ── Step 3: Check pending confirmation from previous candle ───────────
        if (_pending is not null)
        {
            if (TryConfirm(_pending, candle))
            {
                Emit(_pending.Signal with { Time = candle.Time });
            }
            // Either confirmed or expired — clear pending regardless
            _pending = null;
        }

        // ── Step 4 & 5: Evaluate new pivot for divergence ─────────────────────
        if (newPivot is not null)
        {
            DivergenceSignal? candidate = _divergence.Evaluate(newPivot, candle.Time);

            if (candidate is not null)
            {
                if (IsImmediateConfirmation(candidate, candle))
                {
                    // ── Step 6: Emit immediately ──────────────────────────────
                    Emit(candidate);
                }
                else
                {
                    // Wait for next candle
                    _pending = new PendingSignal(candidate);
                }
            }
        }
    }

    // ── Private ──────────────────────────────────────────────────────────────

    /// <summary>
    /// A signal is immediately confirmed when the divergence candle's colour
    /// already agrees with the signal direction.
    /// </summary>
    private static bool IsImmediateConfirmation(DivergenceSignal signal, Candle candle)
        => signal.SignalType == SignalType.Bullish
            ? candle.IsBullish
            : candle.IsBearish;

    /// <summary>
    /// Called on the candle that follows the divergence candle.
    /// Confirms if the next candle's colour agrees with the signal direction.
    /// </summary>
    private static bool TryConfirm(PendingSignal pending, Candle nextCandle)
        => pending.Signal.SignalType == SignalType.Bullish
            ? nextCandle.IsBullish
            : nextCandle.IsBearish;

    private void Emit(DivergenceSignal signal) => OnSignal?.Invoke(signal);

    // ── Inner type ────────────────────────────────────────────────────────────

    private sealed record PendingSignal(DivergenceSignal Signal);
}
