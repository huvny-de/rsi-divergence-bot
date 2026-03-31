using RSIBot.Engine;

namespace RSIBot.Tests.Unit;

public sealed class RSICalculatorTests
{
    // ── Readiness ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(10, 10)]   // exactly period candles — still needs one more
    [InlineData(10, 5)]    // fewer than period
    [InlineData(14, 13)]
    public void NotReady_WhenFewerThanPeriodPlusOneCandles(int period, int feedCount)
    {
        var calc = new RSICalculator(period);

        for (int i = 0; i < feedCount; i++)
            calc.AddClose(100m + i);

        Assert.False(calc.IsReady);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(14)]
    public void Ready_AfterExactlyPeriodPlusOneCandles(int period)
    {
        var calc = new RSICalculator(period);

        for (int i = 0; i <= period; i++)
            calc.AddClose(100m + i);

        Assert.True(calc.IsReady);
    }

    // ── RSI = 100 (pure gains) ────────────────────────────────────────────────

    [Fact]
    public void Returns100_WhenAllGains()
    {
        // All closes increasing → avgLoss = 0 → RSI = 100
        var calc = new RSICalculator(10);

        for (int i = 0; i <= 10; i++)
            calc.AddClose(100m + i * 10);   // 100, 110, 120, … 200

        Assert.Equal(100m, calc.Value);
    }

    [Fact]
    public void Returns100_WhenAllClosesEqual()
    {
        // No changes → avgLoss = 0 → RSI = 100 (special-case in code)
        var calc = new RSICalculator(10);

        for (int i = 0; i <= 10; i++)
            calc.AddClose(100m);

        Assert.Equal(100m, calc.Value);
    }

    // ── RSI = 0 (pure loss after equal warmup) ────────────────────────────────

    [Fact]
    public void Returns0_WhenFirstMoveAfterFlatWarmupIsLoss()
    {
        // Flat warmup → avgGain=0, avgLoss=0 (RSI=100).
        // First real change is a loss → avgGain stays 0 → RSI=0.
        var calc = new RSICalculator(10);

        for (int i = 0; i <= 10; i++)
            calc.AddClose(100m);        // flat warmup

        calc.AddClose(90m);             // loss of 10

        Assert.True(calc.IsReady);
        Assert.Equal(0m, calc.Value);
    }

    // ── RSI = 50 (perfectly balanced) ────────────────────────────────────────

    [Fact]
    public void Returns50_WhenGainsAndLossesAreEqual()
    {
        // Alternating +5 / -5 for 10 changes → avgGain = avgLoss → RSI = 50
        // Closes: 100, 105, 100, 105, 100, 105, 100, 105, 100, 105, 100
        var calc = new RSICalculator(10);
        decimal price = 100m;

        calc.AddClose(price);
        for (int i = 0; i < 5; i++)
        {
            calc.AddClose(price += 5);
            calc.AddClose(price -= 5);
        }

        Assert.True(calc.IsReady);
        Assert.Equal(50m, calc.Value);
    }

    // ── Incremental update after warmup ───────────────────────────────────────

    [Fact]
    public void ValueUpdates_OnEachSubsequentClose()
    {
        // After warmup at RSI=100, feeding a loss must lower the RSI.
        var calc = new RSICalculator(10);

        for (int i = 0; i <= 10; i++)
            calc.AddClose(1000m + i * 10);  // all gains → RSI=100

        calc.AddClose(990m);   // loss of 20 (1000→990)

        Assert.True(calc.IsReady);
        Assert.True(calc.Value < 100m, $"RSI should have dropped below 100, was {calc.Value}");
        Assert.True(calc.Value > 0m,   $"RSI should be above 0, was {calc.Value}");
    }

    [Fact]
    public void ValueBounded_Between0And100()
    {
        var calc = new RSICalculator(10);
        decimal price = 500m;

        // Warmup: alternating moves
        calc.AddClose(price);
        for (int i = 0; i < 5; i++)
        {
            calc.AddClose(price += 7);
            calc.AddClose(price -= 5);
        }

        // Feed 50 random-ish candles and verify bounds always hold
        for (int i = 0; i < 50; i++)
        {
            price += (i % 3 == 0) ? -15m : 10m;
            calc.AddClose(price);
            Assert.InRange(calc.Value, 0m, 100m);
        }
    }

    [Fact]
    public void Constructor_ThrowsOnPeriodLessThan2()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RSICalculator(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RSICalculator(0));
    }
}
