using RSIBot.Config;
using RSIBot.Engine;
using RSIBot.Models;
using RSIBot.Tests.Helpers;

namespace RSIBot.Tests.Integration;

/// <summary>
/// End-to-end tests that drive the full <see cref="DivergenceEngine"/> pipeline
/// with hand-crafted candle sequences whose RSI values have been pre-calculated.
///
/// All sequences use M15 settings (RSI period=10, extreme threshold=30/70).
///
/// ─────────────────────────────────────────────────────────────────────────────
/// BULLISH DIVERGENCE SEQUENCE  (verified RSI math)
/// ─────────────────────────────────────────────────────────────────────────────
///
/// Warmup C0–C10 (11 candles, alternating +5/−4):
///   Closes: 1000,1005,1001,1006,1002,1007,1003,1008,1004,1009,1005
///   10 changes: +5,−4,+5,−4,+5,−4,+5,−4,+5,−4
///   avgGain=2.5  avgLoss=2.0  RSI≈55.6
///
/// C11: close=985 (−20)  avgGain=2.25  avgLoss=4.0    RSI=36.0
/// C12: close=965 (−20)  avgGain=2.025 avgLoss=5.6    RSI=26.57  ← Pivot Low candidate (L=960)
/// C13: close=990 (+25)  avgGain=4.3225 avgLoss=5.04  RSI=46.2   ← confirms C12 as Pivot Low 1
///
/// C14: close=955 (−35)  avgGain=3.890  avgLoss=8.036 RSI=32.6
/// C15: close=935 (−20)  avgGain=3.501  avgLoss=9.232 RSI=27.5   ← Pivot Low candidate (L=930)
/// C16: close=950 (+15)  — confirms C15 as Pivot Low 2 + immediate green confirmation
///
/// Divergence check at C16:
///   Pivot1: Price=960, RSI=26.57
///   Pivot2: Price=930, RSI=27.5
///   price  ↓ (930 < 960) ✓   rsi ↑ (27.5 > 26.57) ✓   rsi2 ≤ 30 ✓
///   → BULLISH SIGNAL ✓
///
/// ─────────────────────────────────────────────────────────────────────────────
/// BEARISH DIVERGENCE SEQUENCE  (verified RSI math)
/// ─────────────────────────────────────────────────────────────────────────────
///
/// Warmup C0–C10 (all +10):
///   Closes: 1000,1010,...,1100
///   avgGain=10  avgLoss=0  RSI=100
///
/// C11: close=1110 (+10)  RSI=100  (avgLoss stays 0)
/// C12: close=1120 (+10)  RSI=100  ← Pivot High candidate (H=1130)
/// C13: close=1098 (−22)  avgGain=9.0  avgLoss=2.2  RSI=80.3  ← confirms C12 as Pivot High 1
///
/// C14: close=1120 (+22)  avgGain=10.3  avgLoss=1.98  RSI=83.9
/// C15: close=1145 (+25)  avgGain=11.77 avgLoss=1.782 RSI=86.9  ← Pivot High candidate (H=1155)
/// C16: close=1122 (−23)  — confirms C15 as Pivot High 2 + immediate red confirmation
///
/// Divergence check at C16:
///   Pivot1: Price=1130, RSI=100
///   Pivot2: Price=1155, RSI=86.9
///   price  ↑ (1155 > 1130) ✓   rsi ↓ (86.9 &lt; 100) ✓   rsi2 ≥ 70 ✓
///   → BEARISH SIGNAL ✓
/// </summary>
public sealed class DivergenceEngineTests
{
    // ── Bullish divergence — signal confirmed on the divergence candle itself ──

    [Fact]
    public void Bullish_SignalEmitted_WhenDivergenceCandleIsGreen()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        foreach (var c in BullishDivergenceSequence())
            engine.OnCandleClose(c);

        Assert.Single(signals);
        Assert.Equal(SignalType.Bullish, signals[0].SignalType);
        // Price and RSI come from Pivot Low 2
        Assert.Equal(930m, signals[0].Price);
        Assert.True(signals[0].Rsi <= 30m,
            $"RSI at signal ({signals[0].Rsi:F4}) should be ≤ 30");
        Assert.True(signals[0].Rsi > 0m);
    }

    // ── Bullish divergence — divergence candle is red, next candle is green ───

    [Fact]
    public void Bullish_SignalEmitted_OnNextCandle_WhenDivergenceCandleIsRed()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        // Same as bullish sequence but replace C16 with a red candle,
        // then add C17 as green.
        var candles = BullishDivergenceSequence(confirmCandleIsGreen: false).ToList();
        // C17: open=940, close=958 → green
        candles.Add(CandleBuilder.Bull(open: 940m, close: 958m, index: 17));

        foreach (var c in candles)
            engine.OnCandleClose(c);

        Assert.Single(signals);
        Assert.Equal(SignalType.Bullish, signals[0].SignalType);
    }

    // ── Bullish divergence — no confirmation (both follow-up candles are red) ─

    [Fact]
    public void Bullish_NoSignal_WhenConfirmationCandleIsRed_AndNoFollowUp()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        // Replace C16 with a red candle — signal goes pending
        // Then add C17 also red — pending cleared without emitting
        var candles = BullishDivergenceSequence(confirmCandleIsGreen: false).ToList();
        candles.Add(CandleBuilder.Bear(open: 940m, close: 928m, index: 17)); // red C17

        foreach (var c in candles)
            engine.OnCandleClose(c);

        Assert.Empty(signals);
    }

    // ── Bearish divergence — signal confirmed on the divergence candle itself ─

    [Fact]
    public void Bearish_SignalEmitted_WhenDivergenceCandleIsRed()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        foreach (var c in BearishDivergenceSequence())
            engine.OnCandleClose(c);

        Assert.Single(signals);
        Assert.Equal(SignalType.Bearish, signals[0].SignalType);
        Assert.Equal(1155m, signals[0].Price);
        Assert.True(signals[0].Rsi >= 70m,
            $"RSI at signal ({signals[0].Rsi:F4}) should be ≥ 70");
    }

    // ── Bearish divergence — divergence candle is green, next candle is red ───

    [Fact]
    public void Bearish_SignalEmitted_OnNextCandle_WhenDivergenceCandleIsGreen()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        var candles = BearishDivergenceSequence(confirmCandleIsRed: false).ToList();
        // C17: open=1148, close=1138 → red
        candles.Add(CandleBuilder.Bear(open: 1148m, close: 1138m, index: 17));

        foreach (var c in candles)
            engine.OnCandleClose(c);

        Assert.Single(signals);
        Assert.Equal(SignalType.Bearish, signals[0].SignalType);
    }

    // ── No spurious signals during warmup ─────────────────────────────────────

    [Fact]
    public void NoSignal_DuringRsiWarmup()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        // Only feed the 11 warmup candles — RSI just became ready, no pivots yet
        foreach (var c in CandleBuilder.WarmupM15())
            engine.OnCandleClose(c);

        Assert.Empty(signals);
    }

    // ── Pivot signal metadata ──────────────────────────────────────────────────

    [Fact]
    public void BullishSignal_ContainsBothPivots_WithCorrectRelationship()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        foreach (var c in BullishDivergenceSequence())
            engine.OnCandleClose(c);

        Assert.Single(signals);
        var s = signals[0];

        // Core divergence invariants
        Assert.True(s.Pivot2.Price < s.Pivot1.Price, "Price should make lower low");
        Assert.True(s.Pivot2.Rsi  > s.Pivot1.Rsi,   "RSI should make higher low");
        Assert.True(s.Pivot2.Rsi  <= 30m,            "RSI must be in extreme zone");
        Assert.Equal(PivotType.Low, s.Pivot1.PivotType);
        Assert.Equal(PivotType.Low, s.Pivot2.PivotType);
    }

    [Fact]
    public void BearishSignal_ContainsBothPivots_WithCorrectRelationship()
    {
        var signals = new List<DivergenceSignal>();
        var engine  = new DivergenceEngine(TimeframeSettings.M15);
        engine.OnSignal += signals.Add;

        foreach (var c in BearishDivergenceSequence())
            engine.OnCandleClose(c);

        Assert.Single(signals);
        var s = signals[0];

        Assert.True(s.Pivot2.Price > s.Pivot1.Price, "Price should make higher high");
        Assert.True(s.Pivot2.Rsi  < s.Pivot1.Rsi,   "RSI should make lower high");
        Assert.True(s.Pivot2.Rsi  >= 70m,            "RSI must be in extreme zone");
        Assert.Equal(PivotType.High, s.Pivot1.PivotType);
        Assert.Equal(PivotType.High, s.Pivot2.PivotType);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Candle sequence builders
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// 17-candle sequence that produces one bullish divergence signal.
    ///
    /// C0–C10  : Warmup (RSI period=10 → ready after C10, RSI≈55.6)
    /// C11–C12 : Drop (RSI sinks to 26.57, Low=960 at C12)
    /// C13     : Bounce → confirms C12 as Pivot Low 1 (Price=960, RSI=26.57)
    /// C14–C15 : Second drop (RSI=27.5, Low=930 at C15)
    /// C16     : Bounce → confirms C15 as Pivot Low 2 + candle confirmation
    /// </summary>
    private static IEnumerable<Candle> BullishDivergenceSequence(bool confirmCandleIsGreen = true)
    {
        // Warmup C0–C10
        foreach (var c in CandleBuilder.WarmupM15())
            yield return c;

        // C11: drop -20 from 1005
        yield return CandleBuilder.Ohlc(open: 1005, high: 1005, low: 985, close: 985, index: 11);

        // C12: drop -20 from 985, set Low=960 (will be Pivot Low 1 price)
        yield return CandleBuilder.Ohlc(open: 985, high: 985, low: 960, close: 965, index: 12);

        // C13: bounce +25 from 965, Low=970 > 960 → confirms C12 as Pivot Low
        yield return CandleBuilder.Ohlc(open: 965, high: 995, low: 970, close: 990, index: 13);

        // C14: sell-off -35 from 990, Low=960
        yield return CandleBuilder.Ohlc(open: 990, high: 990, low: 960, close: 955, index: 14);

        // C15: further drop -20 from 955, Low=930 < 960 (will be Pivot Low 2 price)
        yield return CandleBuilder.Ohlc(open: 955, high: 955, low: 930, close: 935, index: 15);

        // C16: bounce confirms C15 as Pivot Low 2; candle color drives immediate confirmation
        if (confirmCandleIsGreen)
            // Green: open=935, close=950 → IsBullish → immediate confirmation
            yield return CandleBuilder.Ohlc(open: 935, high: 960, low: 940, close: 950, index: 16);
        else
            // Red: open=950, close=940 → IsBearish → goes to pending
            yield return CandleBuilder.Ohlc(open: 950, high: 952, low: 936, close: 940, index: 16);
    }

    /// <summary>
    /// 17-candle sequence that produces one bearish divergence signal.
    ///
    /// C0–C10  : Warmup all-up +10 (RSI=100 after C10)
    /// C11–C12 : Continued rise → RSI=100, High=1130 at C12
    /// C13     : Drop → confirms C12 as Pivot High 1 (Price=1130, RSI=100)
    /// C14–C15 : Recovery + new high at C15 (High=1155, RSI≈86.9 &lt; 100)
    /// C16     : Drop → confirms C15 as Pivot High 2 + candle confirmation
    /// </summary>
    private static IEnumerable<Candle> BearishDivergenceSequence(bool confirmCandleIsRed = true)
    {
        // Warmup C0–C10: all-up candles, RSI=100
        foreach (var c in CandleBuilder.WarmupAllUp())
            yield return c;

        // C11: +10 from 1100 → close=1110, RSI stays 100
        yield return CandleBuilder.Ohlc(open: 1100, high: 1115, low: 1100, close: 1110, index: 11);

        // C12: +10 → close=1120, High=1130 (Pivot High 1 candidate), RSI=100
        yield return CandleBuilder.Ohlc(open: 1110, high: 1130, low: 1110, close: 1120, index: 12);

        // C13: -22 → close=1098, High=1122 < 1130 → confirms C12 as Pivot High 1
        yield return CandleBuilder.Ohlc(open: 1120, high: 1122, low: 1095, close: 1098, index: 13);

        // C14: +22 → close=1120
        yield return CandleBuilder.Ohlc(open: 1098, high: 1122, low: 1098, close: 1120, index: 14);

        // C15: +25 → close=1145, High=1155 (Pivot High 2 candidate), RSI≈86.9
        yield return CandleBuilder.Ohlc(open: 1120, high: 1155, low: 1120, close: 1145, index: 15);

        // C16: drop confirms C15 as Pivot High 2; candle color controls confirmation path
        if (confirmCandleIsRed)
            // Red: open=1145, close=1122 → IsBearish → immediate confirmation
            yield return CandleBuilder.Ohlc(open: 1145, high: 1148, low: 1118, close: 1122, index: 16);
        else
            // Green: open=1122, close=1140 → IsBullish → goes to pending
            yield return CandleBuilder.Ohlc(open: 1122, high: 1148, low: 1120, close: 1140, index: 16);
    }
}
