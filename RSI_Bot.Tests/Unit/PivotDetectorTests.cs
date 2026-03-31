using RSIBot.Engine;
using RSIBot.Models;
using RSIBot.Tests.Helpers;

namespace RSIBot.Tests.Unit;

public sealed class PivotDetectorTests
{
    // ── Window not full yet ───────────────────────────────────────────────────

    [Fact]
    public void ReturnsNull_WhenOnlyOneCandle()
    {
        var detector = new PivotDetector();
        var result = detector.Feed(CandleBuilder.Flat(100), rsi: 50m);
        Assert.Null(result);
    }

    [Fact]
    public void ReturnsNull_WhenOnlyTwoCandles()
    {
        var detector = new PivotDetector();
        detector.Feed(CandleBuilder.Flat(100), rsi: 50m);
        var result = detector.Feed(CandleBuilder.Flat(105), rsi: 52m);
        Assert.Null(result);
    }

    // ── Pivot Low detection ───────────────────────────────────────────────────

    [Fact]
    public void DetectsPivotLow_WhenMiddleLowIsLowest()
    {
        // Lows: 100 → 90 → 95   →  90 < 100 AND 90 < 95 ✓
        var detector = new PivotDetector();

        detector.Feed(CandleBuilder.Ohlc(100, 105, 100, 102, index: 0), rsi: 40m);   // Low=100
        detector.Feed(CandleBuilder.Ohlc(102, 105,  90,  92, index: 1), rsi: 28m);   // Low=90  ← candidate
        var pivot = detector.Feed(CandleBuilder.Ohlc(92, 100,  95,  98, index: 2), rsi: 35m);  // Low=95

        Assert.NotNull(pivot);
        Assert.Equal(PivotType.Low, pivot.PivotType);
        Assert.Equal(90m, pivot.Price);
        Assert.Equal(28m, pivot.Rsi);
        Assert.Equal(1,   pivot.Index);  // index of the middle candle
    }

    [Fact]
    public void DetectsPivotLow_WhenMiddleLowEqualsPrev_IsNotPivot()
    {
        // Lows: 100 → 100 → 95   →  mid.Low = prev.Low (not strictly less)
        var detector = new PivotDetector();

        detector.Feed(CandleBuilder.Ohlc(100, 105, 100, 102), rsi: 40m);
        detector.Feed(CandleBuilder.Ohlc(102, 105, 100,  103), rsi: 38m);   // Low=100, same as prev
        var pivot = detector.Feed(CandleBuilder.Ohlc(103, 108,  95, 97), rsi: 35m);

        Assert.Null(pivot);
    }

    // ── Pivot High detection ──────────────────────────────────────────────────

    [Fact]
    public void DetectsPivotHigh_WhenMiddleHighIsHighest()
    {
        // Highs: 105 → 120 → 115  →  120 > 105 AND 120 > 115 ✓
        var detector = new PivotDetector();

        detector.Feed(CandleBuilder.Ohlc(100, 105, 98, 102, index: 0), rsi: 60m);   // High=105
        detector.Feed(CandleBuilder.Ohlc(102, 120, 100, 115, index: 1), rsi: 72m);  // High=120 ← candidate
        var pivot = detector.Feed(CandleBuilder.Ohlc(115, 118, 110, 112, index: 2), rsi: 65m); // High=118

        Assert.NotNull(pivot);
        Assert.Equal(PivotType.High, pivot.PivotType);
        Assert.Equal(120m, pivot.Price);
        Assert.Equal(72m,  pivot.Rsi);
        Assert.Equal(1,    pivot.Index);
    }

    // ── No pivot in trending / flat sequences ─────────────────────────────────

    [Fact]
    public void ReturnsNull_WhenTrendingUp()
    {
        // Highs/Lows both increasing — no pivot high or low
        var detector = new PivotDetector();

        detector.Feed(CandleBuilder.Ohlc(100, 110, 100, 108), rsi: 55m);
        detector.Feed(CandleBuilder.Ohlc(108, 120, 108, 118), rsi: 60m);
        var result = detector.Feed(CandleBuilder.Ohlc(118, 130, 118, 128), rsi: 65m);

        Assert.Null(result);
    }

    [Fact]
    public void ReturnsNull_WhenTrendingDown()
    {
        // Lows decreasing — the middle candle is never the lowest (confirmed by next)
        var detector = new PivotDetector();

        detector.Feed(CandleBuilder.Ohlc(110, 115, 105, 108), rsi: 40m);
        detector.Feed(CandleBuilder.Ohlc(108, 112,  98, 100), rsi: 35m);
        var result = detector.Feed(CandleBuilder.Ohlc(100, 105,  90,  92), rsi: 28m);

        // Mid.Low=98 is NOT < next.Low=90 → no pivot low
        Assert.Null(result);
    }

    // ── RSI value is stored at the pivot candle's time ─────────────────────────

    [Fact]
    public void PivotRsi_MatchesRsiWhenPivotCandleWasFed()
    {
        var detector = new PivotDetector();

        detector.Feed(CandleBuilder.Ohlc(100, 105, 100, 102), rsi: 50m);
        detector.Feed(CandleBuilder.Ohlc(102, 105,  88,  90), rsi: 22m);  // ← pivot candle, RSI=22
        var pivot = detector.Feed(CandleBuilder.Ohlc(90, 98,  92,  96),   rsi: 30m);  // confirmation, RSI=30

        Assert.NotNull(pivot);
        // Should carry RSI from the moment the pivot candle (middle) was added
        Assert.Equal(22m, pivot.Rsi);
    }
}
