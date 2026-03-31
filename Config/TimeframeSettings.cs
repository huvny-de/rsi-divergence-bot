namespace RSIBot.Config;

/// <summary>
/// RSI and divergence parameters per timeframe.
/// </summary>
public sealed record TimeframeSettings
{
    public int     RsiPeriod        { get; init; }
    public decimal OversoldLevel    { get; init; }
    public decimal OverboughtLevel  { get; init; }

    /// <summary>
    /// Minimum RSI level a pivot low must have reached to qualify for bullish divergence.
    /// </summary>
    public decimal PivotRsiExtremeLow  { get; init; }

    /// <summary>
    /// Maximum RSI level a pivot high must have reached to qualify for bearish divergence.
    /// </summary>
    public decimal PivotRsiExtremeHigh { get; init; }

    // ── Presets ─────────────────────────────────────────────────────────────

    /// <summary>M15: RSI(10), extremes at 30 / 70.</summary>
    public static readonly TimeframeSettings M15 = new()
    {
        RsiPeriod           = 10,
        OversoldLevel       = 30m,
        OverboughtLevel     = 70m,
        PivotRsiExtremeLow  = 30m,
        PivotRsiExtremeHigh = 70m
    };

    /// <summary>H1 / H4 / Daily: RSI(14), pivot extreme at 30 / 70, divergence window 35 / 65.</summary>
    public static readonly TimeframeSettings H1 = new()
    {
        RsiPeriod           = 14,
        OversoldLevel       = 35m,
        OverboughtLevel     = 65m,
        PivotRsiExtremeLow  = 30m,
        PivotRsiExtremeHigh = 70m
    };

    public static readonly TimeframeSettings H4    = H1;
    public static readonly TimeframeSettings Daily = H1;
}
