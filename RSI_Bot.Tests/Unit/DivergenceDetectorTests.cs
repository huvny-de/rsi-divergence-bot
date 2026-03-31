using RSIBot.Config;
using RSIBot.Engine;
using RSIBot.Models;

namespace RSIBot.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="DivergenceDetector"/>.
/// Pivots are injected directly — no candle or RSI calculation dependency.
/// </summary>
public sealed class DivergenceDetectorTests
{
    private static readonly TimeframeSettings M15 = TimeframeSettings.M15;
    private static readonly DateTime T0 = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // ── Single pivot — no comparison possible yet ─────────────────────────────

    [Fact]
    public void ReturnsNull_WithOnlyOneLow()
    {
        var detector = new DivergenceDetector(M15);
        var low1 = MakeLow(index: 0, price: 100m, rsi: 28m);
        Assert.Null(detector.Evaluate(low1, T0));
    }

    [Fact]
    public void ReturnsNull_WithOnlyOneHigh()
    {
        var detector = new DivergenceDetector(M15);
        var high1 = MakeHigh(index: 0, price: 100m, rsi: 72m);
        Assert.Null(detector.Evaluate(high1, T0));
    }

    // ── Bullish divergence ────────────────────────────────────────────────────

    [Fact]
    public void Bullish_Detected_WhenPriceLowerAndRsiHigherAndExtreme()
    {
        // price ↓ (95 < 100) AND rsi ↑ (29 > 28) AND rsi ≤ 30
        var detector = new DivergenceDetector(M15);

        detector.Evaluate(MakeLow(0, price: 100m, rsi: 28m), T0);
        var signal = detector.Evaluate(MakeLow(5, price: 95m, rsi: 29m), T0);

        Assert.NotNull(signal);
        Assert.Equal(SignalType.Bullish, signal.SignalType);
        Assert.Equal(95m, signal.Price);
        Assert.Equal(29m, signal.Rsi);
    }

    [Fact]
    public void Bullish_Null_WhenRsiNotExtreme()
    {
        // rsi2 = 35 > PivotRsiExtremeLow (30) → rejected
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeLow(0, price: 100m, rsi: 28m), T0);
        var signal = detector.Evaluate(MakeLow(5, price: 95m, rsi: 35m), T0);
        Assert.Null(signal);
    }

    [Fact]
    public void Bullish_Null_WhenPriceIsNotLower()
    {
        // price2 = 105 > price1 = 100 → no lower low
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeLow(0, price: 100m, rsi: 28m), T0);
        var signal = detector.Evaluate(MakeLow(5, price: 105m, rsi: 29m), T0);
        Assert.Null(signal);
    }

    [Fact]
    public void Bullish_Null_WhenPriceIsEqual()
    {
        // price2 = price1 → not strictly lower
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeLow(0, price: 100m, rsi: 28m), T0);
        var signal = detector.Evaluate(MakeLow(5, price: 100m, rsi: 29m), T0);
        Assert.Null(signal);
    }

    [Fact]
    public void Bullish_Null_WhenRsiIsNotHigher()
    {
        // rsi2 < rsi1 → RSI did not diverge upward
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeLow(0, price: 100m, rsi: 28m), T0);
        var signal = detector.Evaluate(MakeLow(5, price: 95m, rsi: 25m), T0);
        Assert.Null(signal);
    }

    [Fact]
    public void Bullish_Null_WhenRsiIsEqual()
    {
        // rsi2 = rsi1 → not strictly higher
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeLow(0, price: 100m, rsi: 28m), T0);
        var signal = detector.Evaluate(MakeLow(5, price: 95m, rsi: 28m), T0);
        Assert.Null(signal);
    }

    // ── Bearish divergence ────────────────────────────────────────────────────

    [Fact]
    public void Bearish_Detected_WhenPriceHigherAndRsiLowerAndExtreme()
    {
        // price ↑ (105 > 100) AND rsi ↓ (72 < 75) AND rsi ≥ 70
        var detector = new DivergenceDetector(M15);

        detector.Evaluate(MakeHigh(0, price: 100m, rsi: 75m), T0);
        var signal = detector.Evaluate(MakeHigh(5, price: 105m, rsi: 72m), T0);

        Assert.NotNull(signal);
        Assert.Equal(SignalType.Bearish, signal.SignalType);
        Assert.Equal(105m, signal.Price);
        Assert.Equal(72m,  signal.Rsi);
    }

    [Fact]
    public void Bearish_Null_WhenRsiNotExtreme()
    {
        // rsi2 = 65 < PivotRsiExtremeHigh (70) → rejected
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeHigh(0, price: 100m, rsi: 75m), T0);
        var signal = detector.Evaluate(MakeHigh(5, price: 105m, rsi: 65m), T0);
        Assert.Null(signal);
    }

    [Fact]
    public void Bearish_Null_WhenPriceIsNotHigher()
    {
        // price2 = 95 < price1 = 100 → no higher high
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeHigh(0, price: 100m, rsi: 75m), T0);
        var signal = detector.Evaluate(MakeHigh(5, price: 95m, rsi: 72m), T0);
        Assert.Null(signal);
    }

    [Fact]
    public void Bearish_Null_WhenRsiIsNotLower()
    {
        // rsi2 > rsi1 → RSI did not diverge downward
        var detector = new DivergenceDetector(M15);
        detector.Evaluate(MakeHigh(0, price: 100m, rsi: 72m), T0);
        var signal = detector.Evaluate(MakeHigh(5, price: 105m, rsi: 76m), T0);
        Assert.Null(signal);
    }

    // ── Highs and Lows do not interfere ──────────────────────────────────────

    [Fact]
    public void LowPivots_NotAffectedByHighPivotsBetweenThem()
    {
        // Feed: Low1, High1, Low2 → should detect Low1 vs Low2
        var detector = new DivergenceDetector(M15);

        detector.Evaluate(MakeLow(0,  price: 100m, rsi: 28m), T0);  // Low1
        detector.Evaluate(MakeHigh(3, price: 120m, rsi: 72m), T0);  // High (different bucket)
        var signal = detector.Evaluate(MakeLow(6, price: 95m, rsi: 29m), T0);  // Low2

        Assert.NotNull(signal);
        Assert.Equal(SignalType.Bullish, signal.SignalType);
    }

    // ── Signal properties ─────────────────────────────────────────────────────

    [Fact]
    public void Signal_ContainsBothPivots()
    {
        var detector = new DivergenceDetector(M15);
        var p1 = MakeLow(0, 100m, 27m);
        var p2 = MakeLow(5, 95m,  29m);

        detector.Evaluate(p1, T0);
        var signal = detector.Evaluate(p2, T0);

        Assert.NotNull(signal);
        Assert.Equal(p1, signal.Pivot1);
        Assert.Equal(p2, signal.Pivot2);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Pivot MakeLow(int index, decimal price, decimal rsi)
        => new() { Index = index, Price = price, Rsi = rsi, PivotType = PivotType.Low };

    private static Pivot MakeHigh(int index, decimal price, decimal rsi)
        => new() { Index = index, Price = price, Rsi = rsi, PivotType = PivotType.High };
}
