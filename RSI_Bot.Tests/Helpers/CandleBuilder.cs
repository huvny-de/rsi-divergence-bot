using RSIBot.Models;

namespace RSIBot.Tests.Helpers;

/// <summary>
/// Lightweight factory for building <see cref="Candle"/> instances in tests.
/// </summary>
public static class CandleBuilder
{
    private static readonly DateTime Base = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>All four OHLC values specified explicitly.</summary>
    public static Candle Ohlc(decimal open, decimal high, decimal low, decimal close, int index = 0)
        => new() { Time = Base.AddMinutes(index * 15), Open = open, High = high, Low = low, Close = close };

    /// <summary>Flat candle — all OHLC equal to <paramref name="price"/>.</summary>
    public static Candle Flat(decimal price, int index = 0)
        => Ohlc(price, price, price, price, index);

    /// <summary>
    /// Bullish candle — High = close, Low = open.
    /// </summary>
    public static Candle Bull(decimal open, decimal close, int index = 0)
        => Ohlc(open, close, open, close, index);

    /// <summary>
    /// Bearish candle — High = open, Low = close.
    /// </summary>
    public static Candle Bear(decimal open, decimal close, int index = 0)
        => Ohlc(open, open, close, close, index);

    /// <summary>
    /// Builds the warmup candle sequence used across integration tests.
    ///
    /// Sequence (11 candles, period=10 for M15):
    ///   Alternating +5 / -4 moves starting from 1000.
    ///   Closes: 1000, 1005, 1001, 1006, 1002, 1007, 1003, 1008, 1004, 1009, 1005
    ///   → avgGain=2.5, avgLoss=2.0, RSI≈55.6 after last candle
    /// </summary>
    public static Candle[] WarmupM15()
    {
        decimal[] closes = [1000, 1005, 1001, 1006, 1002, 1007, 1003, 1008, 1004, 1009, 1005];
        return closes.Select((c, i) => Flat(c, i)).ToArray();
    }

    /// <summary>
    /// Builds the warmup candle sequence for bearish divergence test.
    ///
    /// 11 flat-up candles each +10 → avgGain=10, avgLoss=0, RSI=100
    /// </summary>
    public static Candle[] WarmupAllUp()
    {
        decimal[] closes = [1000, 1010, 1020, 1030, 1040, 1050, 1060, 1070, 1080, 1090, 1100];
        return closes.Select((c, i) => Flat(c, i)).ToArray();
    }
}
